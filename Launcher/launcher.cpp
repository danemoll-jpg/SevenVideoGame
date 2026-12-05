#define UNICODE
#define _UNICODE
#include "core.hpp"
#include <shellapi.h>
#include <gdiplus.h>
#include <xinput.h>
#include <thread>
#include <memory>
#include <fstream>
#include <cmath>
#pragma comment(lib,"gdiplus.lib")
#pragma comment(lib,"user32.lib")
#pragma comment(lib,"gdi32.lib")
using namespace wr;
// 7: The Observer's launcher (Round 8): Dan's standard launcher, renamed and made monochrome (black, white and grays only).
// Installs, checks, updates (signed by the publisher key pinned in pinned_key.hpp) and starts Unity\Builds\Seven (SevenDemo.exe).
//
// QF59 (Dan, 2026-12-05; launcher build 2):
//  - The window is one 1280x800 screen (scaled to the window; the Steam Deck's size), the cover art behind it. While it updates it shows
//    the stage ("Checking for updates…", "Downloading 1.1.0-rc18…", "Checking the download…", "Installing…", "Checking files…",
//    "Backing up saves…", "Starting the game…") with a progress bar, MB, speed and time left. B / Esc skips and plays the installed version.
//  - After an update the game ALWAYS starts: opening the menu during the automatic update (any other button, a touch on the Deck's screen,
//    a button still held from Steam's Play) no longer cancels the start that follows it; a start is retried (CreateProcess twice, a game
//    that closes before it is up once more); if it still fails the window says so with "Play current version" selected.
//  - Never over a running game: a game that is alive but slow to report back (a first start under Proton) is waited for in silence.
//  - Steam / Proton keep the game alive only while the process Steam started runs: this launcher stays until the game exits, and its
//    self-update now waits for the new launcher it starts (it used to exit at once). The game also swaps in a newer signed launcher itself
//    (LauncherSwap.cs, given -sevenLauncherBuild), so a self-update restart is rarely needed at all.
//  - Every step of the start is logged in recovery.log ("START ...").
static HWND window;static std::unique_ptr<Store> store;static fs::path cover,ready,testSave,evidence;
static std::wstring version,noted,message;
static UpdateInfo update;static std::thread worker;
static bool busy=false,playAfter=false,playNow=false,autoFlow=false,closing=false,testing=false,readySeen=false,windowSeen=false,timeoutShown=false,menuOpen=false,started=false;
static int selected=0,shots=0,startAttempts=0;static PROCESS_INFORMATION child{};static uint64_t launched=0,autoPlayAt=0,retryAt=0,inputFrom=0;
static std::string nonce,catalog=CatalogURL;
static std::vector<std::pair<uint64_t,UINT>> testPresses;   // --test-press <ms>:<up|down|a|b>: a self-check presses buttons like a player (QF59: the menu opened mid-update)
static constexpr UINT Done=WM_APP+1,ProgressMessage=WM_APP+2;
static constexpr float W=1280,H=800;   // the logical screen; drawn scaled to the window
static std::vector<std::wstring> labels={L"Play current version",L"Check for updates",L"Update game and play",L"Restore previous version",L"Cancel check or download",L"Exit"};
static constexpr int Items=6;

// ---- What the screen shows: a stage, optional progress, a speed estimate ----
struct Stage{std::wstring title,detail;uint64_t done=0,total=0;bool bar=false;std::string key;uint64_t since=0,sampleAt=0,sampleBytes=0;double speed=0;};
static Stage stage;
static void SetStage(const std::wstring& title,const std::wstring& detail=L"",const std::string& key=""){
 stage=Stage{};stage.title=title;stage.detail=detail;stage.key=key;stage.since=GetTickCount64();InvalidateRect(window,nullptr,FALSE);}
static std::wstring MB(uint64_t b){wchar_t t[64];if(b>=1024ULL*1024*1024*10)swprintf(t,64,L"%.1f GB",b/1073741824.0);else swprintf(t,64,L"%llu MB",(unsigned long long)(b>>20));return t;}
static std::wstring TimeLeft(double seconds){if(!(seconds>0)||seconds>36000)return L"";int s=(int)std::ceil(seconds);if(s<60)return L"about "+std::to_wstring(s)+L" s left";return L"about "+std::to_wstring((s+59)/60)+L" min left";}
struct ProgressData{std::string key;uint64_t done,total;};
static void OnProgress(const ProgressData& p){
 std::wstring ver=update.game.is_object()&&update.game.contains("version")?Wide(update.game["version"].get<std::string>()):L"the update";
 if(p.key!=stage.key){
  std::wstring title=p.key=="Downloading"?L"Downloading "+ver+L"…":p.key=="Checking the download"?L"Checking the download…":p.key=="Installing"?L"Installing "+ver+L"…":
   p.key=="Checking files"?L"Checking files…":p.key=="Backing up saves"?L"Backing up saves…":p.key=="Removing the older version"?L"Tidying up the older version…":Wide(p.key)+L"…";
  SetStage(title,L"",p.key);stage.sampleAt=GetTickCount64();stage.sampleBytes=p.done;}
 stage.done=p.done;stage.total=p.total;stage.bar=p.total>0;
 auto now=GetTickCount64();if(now-stage.sampleAt>=1000){double inst=(p.done-stage.sampleBytes)*1000.0/(double)(now-stage.sampleAt);stage.speed=stage.speed>0?stage.speed*0.6+inst*0.4:inst;stage.sampleAt=now;stage.sampleBytes=p.done;}
 if(stage.bar){int pct=(int)(p.done*100/std::max<uint64_t>(p.total,1));std::wstring d=MB(p.done)+L" / "+MB(p.total)+L"  ("+std::to_wstring(pct)+L" %)";
  if(stage.speed>0&&p.key=="Downloading"){wchar_t s[64];swprintf(s,64,L"%.1f MB/s",stage.speed/1048576.0);d+=L"    ·    "+std::wstring(s);auto left=TimeLeft((p.total-p.done)/stage.speed);if(!left.empty())d+=L"    ·    "+left;}
  else if(stage.speed>0){auto left=TimeLeft((p.total-p.done)/stage.speed);if(!left.empty())d+=L"    ·    "+left;}
  stage.detail=d;}
 InvalidateRect(window,nullptr,FALSE);}

// Automatic flow on opening: check, install a newer game, then play. B / Esc skips to the installed game; anything else opens the menu
// over it and the flow carries on (it still starts the game when the update is in) until a menu choice is made.
static bool Auto(){return autoFlow;}
struct Completion{std::wstring message;UpdateInfo info;bool checked=false,success=false;};
static std::wstring Quote(const std::wstring& s){std::wstring r=L"\"";size_t slash=0;for(wchar_t c:s){if(c==L'\\'){slash++;continue;}r.append(c==L'\"'?slash*2+1:slash,L'\\');slash=0;r+=c;}r.append(slash*2,L'\\');return r+L"\"";}
static void Refresh(){version=store->Installed()?Wide(store->state["game"]["manifest"]["version"].get<std::string>()):L"Not installed";InvalidateRect(window,nullptr,FALSE);}

// ---- Drawing (GDI+, strictly gray) ----
static std::unique_ptr<Gdiplus::Bitmap> backdrop;
static std::unique_ptr<Gdiplus::FontFamily> family;
static const Gdiplus::FontFamily* Family(){
 auto& f=family;if(f)return f.get();
 for(auto name:{L"Segoe UI",L"Tahoma",L"Arial",L"Liberation Sans",L"DejaVu Sans"}){auto c=std::make_unique<Gdiplus::FontFamily>(name);if(c->GetLastStatus()==Gdiplus::Ok){f=std::move(c);return f.get();}}
 f.reset(Gdiplus::FontFamily::GenericSansSerif()->Clone());return f.get();}   // Proton has no Segoe UI: fall back so text always draws
static void Text(Gdiplus::Graphics& g,const std::wstring& s,float x,float y,float size,BYTE gray,float width,float height=80,bool bold=false,BYTE alpha=255){
 Gdiplus::Font font(Family(),size,bold?Gdiplus::FontStyleBold:Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
 Gdiplus::SolidBrush shadow(Gdiplus::Color(alpha*3/4,0,0,0));g.DrawString(s.c_str(),-1,&font,Gdiplus::RectF(x+2,y+2,width,height),nullptr,&shadow);
 Gdiplus::SolidBrush brush(Gdiplus::Color(alpha,gray,gray,gray));g.DrawString(s.c_str(),-1,&font,Gdiplus::RectF(x,y,width,height),nullptr,&brush);}
// The cover art (Seven-Cover.png, square on 7 and Panther) fills the screen once: gray (luminance), darkened, a soft fade to black below.
static void MakeBackdrop(){
 backdrop=std::make_unique<Gdiplus::Bitmap>((INT)W,(INT)H,PixelFormat32bppARGB);Gdiplus::Graphics g(backdrop.get());g.Clear(Gdiplus::Color(255,10,10,10));
 g.SetInterpolationMode(Gdiplus::InterpolationModeHighQualityBicubic);
 if(fs::exists(cover)){Gdiplus::Bitmap art(cover.c_str());if(art.GetLastStatus()==Gdiplus::Ok&&art.GetWidth()>0){
  float s=std::max(W/art.GetWidth(),H/art.GetHeight())*1.0f;float w=art.GetWidth()*s,h=art.GetHeight()*s;float x=(W-w)/2,y=(H-h)*0.3f;
  const float k=0.42f;Gdiplus::ColorMatrix m={{{0.299f*k,0.299f*k,0.299f*k,0,0},{0.587f*k,0.587f*k,0.587f*k,0,0},{0.114f*k,0.114f*k,0.114f*k,0,0},{0,0,0,1,0},{0,0,0,0,1}}};
  Gdiplus::ImageAttributes a;a.SetColorMatrix(&m);g.DrawImage(&art,Gdiplus::RectF(x,y,w,h),0,0,(Gdiplus::REAL)art.GetWidth(),(Gdiplus::REAL)art.GetHeight(),Gdiplus::UnitPixel,&a);}}
 Gdiplus::LinearGradientBrush fade(Gdiplus::PointF(0,430),Gdiplus::PointF(0,H),Gdiplus::Color(0,0,0,0),Gdiplus::Color(235,0,0,0));g.FillRectangle(&fade,0.f,430.f,W,H-430);
 Gdiplus::LinearGradientBrush top(Gdiplus::PointF(0,0),Gdiplus::PointF(0,170),Gdiplus::Color(200,0,0,0),Gdiplus::Color(0,0,0,0));g.FillRectangle(&top,0.f,0.f,W,170.f);}
static void Draw(Gdiplus::Graphics& g){
 g.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);g.SetTextRenderingHint(Gdiplus::TextRenderingHintAntiAlias);
 if(!backdrop)MakeBackdrop();g.DrawImage(backdrop.get(),0,0,(INT)W,(INT)H);
 Text(g,L"7: THE OBSERVER",48,34,50,255,900,70,true);
 Text(g,L"Installed: "+version+L"    ·    launcher "+std::to_wstring(LauncherBuild),52,100,24,205,900,40);
 if(menuOpen){Gdiplus::SolidBrush panel(Gdiplus::Color(170,0,0,0));g.FillRectangle(&panel,780,150,452,Items*58+16);
  for(int i=0;i<Items;i++){Gdiplus::SolidBrush bg(i==selected?Gdiplus::Color(235,230,230,230):Gdiplus::Color(200,40,40,40));g.FillRectangle(&bg,788.f,158.f+i*58,436.f,50.f);
   Gdiplus::Font font(Family(),25,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);Gdiplus::SolidBrush ink(i==selected?Gdiplus::Color(255,10,10,10):Gdiplus::Color(255,235,235,235));g.DrawString(labels[i].c_str(),-1,&font,Gdiplus::RectF(806.f,166.f+i*58,410.f,40.f),nullptr,&ink);}}
 // The status panel: the stage in large type, the bar, the numbers, a message (notes / errors), the controls.
 Gdiplus::SolidBrush panel(Gdiplus::Color(185,0,0,0));g.FillRectangle(&panel,32.f,540.f,W-64,226.f);
 Text(g,stage.title,56,556,38,255,W-112,54,true);
 float y=616;
 if(stage.bar){float x0=56,w=W-112;Gdiplus::SolidBrush track(Gdiplus::Color(255,58,58,58));g.FillRectangle(&track,x0,y,w,22.f);
  float f=(float)((double)stage.done/(double)std::max<uint64_t>(stage.total,1));Gdiplus::SolidBrush fill(Gdiplus::Color(255,240,240,240));g.FillRectangle(&fill,x0,y,w*std::min(1.f,f),22.f);y+=34;}
 else if(busy||(child.hProcess&&!started)||autoPlayAt){   // no numbers for this stage: a moving band so it never looks stuck
  float x0=56,w=W-112;Gdiplus::SolidBrush track(Gdiplus::Color(255,40,40,40));g.FillRectangle(&track,x0,y,w,8.f);float t=(float)((GetTickCount64()/12)%1000)/1000.f;Gdiplus::SolidBrush fill(Gdiplus::Color(255,200,200,200));g.FillRectangle(&fill,x0+(w-160)*t,y,160.f,8.f);y+=22;}
 if(!stage.detail.empty()){Text(g,stage.detail,56,y,27,225,W-112,40);y+=40;}
 if(!message.empty())Text(g,message,56,y,22,190,W-112,766-y-36);
 Text(g,Auto()?(menuOpen?L"A: choose    ·    B: skip the update and play now    ·    the game starts when the update is in":L"B: skip the update and play now    ·    any other button: menu"):
  L"D-pad: choose    ·    A: confirm    ·    B: back",56,728,22,165,W-112,34);}
static void Snapshot(const std::wstring& name=L"launcher.png"){if(evidence.empty())return;fs::create_directories(evidence);Gdiplus::Bitmap b((INT)W,(INT)H,PixelFormat32bppARGB);Gdiplus::Graphics g(&b);Draw(g);UINT n=0,bytes=0;Gdiplus::GetImageEncodersSize(&n,&bytes);std::vector<BYTE> buffer(bytes);auto enc=(Gdiplus::ImageCodecInfo*)buffer.data();Gdiplus::GetImageEncoders(n,bytes,enc);for(UINT i=0;i<n;i++)if(wcscmp(enc[i].MimeType,L"image/png")==0){b.Save((evidence/name).c_str(),&enc[i].Clsid);break;}}
static void Paint(HWND h){PAINTSTRUCT p;auto dc=BeginPaint(h,&p);RECT r;GetClientRect(h,&r);int cw=std::max<LONG>(1,r.right),ch=std::max<LONG>(1,r.bottom);
 Gdiplus::Bitmap frame(cw,ch,PixelFormat32bppPARGB);{Gdiplus::Graphics g(&frame);g.Clear(Gdiplus::Color(255,0,0,0));float s=std::min(cw/W,ch/H);g.TranslateTransform((cw-W*s)/2,(ch-H*s)/2);g.ScaleTransform(s,s);Draw(g);}
 Gdiplus::Graphics out(dc);out.DrawImage(&frame,0,0);EndPaint(h,&p);}
static bool ToLogical(HWND h,int x,int y,float& lx,float& ly){RECT r;GetClientRect(h,&r);float s=std::min(r.right/W,r.bottom/H);if(s<=0)return false;lx=(x-(r.right-W*s)/2)/s;ly=(y-(r.bottom-H*s)/2)/s;return true;}

// ---- Starting the game ----
static void StartFailed(const std::wstring& why){
 store->Log("START failed: "+Utf8(why));retryAt=0;autoFlow=false;menuOpen=true;selected=0;started=false;
 SetStage(L"The game didn't start");message=why+L"\nChoose Play current version to try again, or Restore previous version. The details are in recovery.log.";
 ShowWindow(window,SW_SHOW);SetForegroundWindow(window);Refresh();if(testing){AtomicWrite(evidence/L"failure.txt",Utf8(why));Snapshot(L"start-failed.png");DestroyWindow(window);}}
static void Play(){
 if(child.hProcess)return;
 if(busy){store->cancel=true;AbortNetwork();playNow=true;SetStage(L"Stopping the update…",L"Then your installed game starts.");return;}
 startAttempts++;retryAt=0;auto exe=store->GamePath();
 SetStage(L"Starting the game…",version);message.clear();
 if(!fs::is_regular_file(exe)){StartFailed(L"The installed game is missing ("+exe.wstring()+L").");return;}
 nonce=std::to_string(GetCurrentProcessId())+"-"+std::to_string(GetTickCount64());ready=store->root/L"startup"/(Wide(nonce)+L".ready");
 std::error_code ec;fs::create_directories(ready.parent_path(),ec);
 std::wstring command=Quote(exe.wstring())+L" -sevenLauncherReady "+Quote(ready.wstring())+L" -sevenLauncherNonce "+Quote(Wide(nonce))+L" -sevenLauncherBuild "+std::to_wstring(LauncherBuild);
 // A launcher self-check (--auto-check / --startup-check) starts the game muted, hidden and in batch mode (standing test rules: muted, never steal focus).
 if(testing){fs::create_directories(testSave);command+=L" -mute -batchmode -logFile "+Quote((evidence/(L"game-"+std::to_wstring(startAttempts)+L".log")).wstring());}
 STARTUPINFOW si{sizeof(si)};if(testing){si.dwFlags=STARTF_USESHOWWINDOW;si.wShowWindow=SW_HIDE;}
 BOOL ok=FALSE;DWORD err=0;for(int i=0;i<2&&!ok;i++){ok=CreateProcessW(exe.c_str(),command.data(),nullptr,nullptr,FALSE,0,nullptr,exe.parent_path().c_str(),&si,&child);if(!ok){err=GetLastError();store->Log("START CreateProcess failed (Windows error "+std::to_string(err)+"), attempt "+std::to_string(i+1));Sleep(1000);}}
 if(!ok){StartFailed(L"Windows could not start the game (error "+std::to_wstring(err)+L").");return;}
 CloseHandle(child.hThread);child.hThread=nullptr;store->SetRunning(child.dwProcessId,exe,nonce);launched=GetTickCount64();readySeen=windowSeen=timeoutShown=started=false;
 store->Log("START attempt "+std::to_string(startAttempts)+": "+Utf8(exe.wstring())+" pid "+std::to_string(child.dwProcessId)+"; launcher "+std::to_string(LauncherBuild)+" stays alive until the game exits");
 if(testing){std::ofstream(evidence/L"auto-status.txt",std::ios::app)<<GetTickCount64()<<" START attempt "<<startAttempts<<"\n";Snapshot(L"auto-start-"+std::to_wstring(startAttempts)+L".png");}}
static BOOL CALLBACK FindChildWindow(HWND h,LPARAM pid){DWORD p;GetWindowThreadProcessId(h,&p);if(p==(DWORD)pid&&IsWindowVisible(h)){windowSeen=true;return FALSE;}return TRUE;}
static BOOL CALLBACK CloseChild(HWND h,LPARAM pid){DWORD p;GetWindowThreadProcessId(h,&p);if(p==(DWORD)pid)PostMessageW(h,WM_CLOSE,0,0);return TRUE;}
static void Started(const char* how){if(started)return;started=true;double s=(GetTickCount64()-launched)/1000.0;char t[160];snprintf(t,160,"START ok (%s) after %.1f s; the launcher waits hidden until the game exits",how,s);store->Log(t);ShowWindow(window,SW_HIDE);}
static void WatchChild(){
 if(!readySeen&&fs::exists(ready)){try{if(Read(ready,1024)==nonce){readySeen=true;store->Log("PASS nonce startup handshake; parent still alive");if(testing)AtomicWrite(evidence/L"startup.json",json{{"ready",true},{"parentAlive",true},{"child",child.dwProcessId},{"attempt",startAttempts},{"game",Utf8(store->GamePath().wstring())},{"save",Utf8(testSave.wstring())}}.dump(2));Started("ready signal");}}catch(...){}}
 if(!windowSeen&&!testing){EnumWindows(FindChildWindow,child.dwProcessId);if(windowSeen){store->Log("START the game's window is up");Started("game window");}}
 if(WaitForSingleObject(child.hProcess,0)==WAIT_OBJECT_0){
  DWORD code=0;GetExitCodeProcess(child.hProcess,&code);CloseHandle(child.hProcess);child.hProcess=nullptr;store->ClearRunning(nonce);
  double life=(launched?(GetTickCount64()-launched)/1000.0:0);char t[160];snprintf(t,160,"Child exit %lu after %.1f s (ready %s, window %s)",(unsigned long)code,life,readySeen?"yes":"no",windowSeen?"yes":"no");store->Log(t);
  if(readySeen||(started&&life>20)){DestroyWindow(window);return;}   // it ran: the player quit (any exit code; Proton's can be non-zero)
  if(startAttempts<2){store->Log("START the game closed before it was up; trying once more");SetStage(L"Starting the game…",L"Trying again…");retryAt=GetTickCount64()+2000;started=false;ShowWindow(window,SW_SHOW);return;}
  StartFailed(L"The game closed while starting (exit code "+std::to_wstring(code)+L").");return;}
 auto age=GetTickCount64()-launched;
 if(testing&&readySeen&&age>12000)EnumWindows(CloseChild,child.dwProcessId);
 else if(!started&&!timeoutShown&&age>90000){timeoutShown=true;store->Log("START no ready signal and no game window after 90 s; the game process is still running");
  if(!testing){SetStage(L"The game is taking a long time to start…");message=L"It is still running. If nothing appears, close it from Steam and start again, or choose Restore previous version.";ShowWindow(window,SW_SHOW);menuOpen=true;selected=0;}
  else{EnumWindows(CloseChild,child.dwProcessId);}}
 else if(started&&!readySeen&&age>90000&&!timeoutShown){timeoutShown=true;store->Log("START the game's window is up but it has not sent its ready signal after 90 s (still running; not shown over the game)");}}

// ---- The update worker ----
static void Work(int action){if(busy||child.hProcess)return;busy=true;store->cancel=false;
 worker=std::thread([action]{auto result=new Completion;try{
  if(action==1){result->info=store->Check(catalog);result->checked=true;auto& i=result->info;result->message=i.gameAvailable?L"7: The Observer "+Wide(i.game["version"])+L" · "+MB(i.game["package"]["bytes"].get<uint64_t>())+L"\n"+Wide(i.game.value("notes","")):L"No newer game available.";
   if(i.musicAvailable)result->message+=L"\nSoundtrack: +"+std::to_wstring(i.added)+L" / changed "+std::to_wstring(i.changed)+L" / removed "+std::to_wstring(i.removed)+L" · "+std::to_wstring(i.musicBytes/1024)+L" KiB";}
  else if(action==2){store->InstallGame(update.game);result->message=L"Game update installed.";}
  else if(action==3){store->InstallMusic(update.music);result->message=L"Soundtrack updated. Personal songs preserved.";}
  else if(action==4){store->Rollback();result->message=L"Previous game selected. Current saves retained; backups available.";}
  result->success=true;}catch(const std::exception& e){result->message=Wide(e.what());store->Log(e.what());}PostMessageW(window,Done,action,(LPARAM)result);});}
static void Skip(){autoPlayAt=0;store->Log("Skip pressed: play the installed version");if(busy){store->cancel=true;AbortNetwork();playNow=true;SetStage(L"Skipped",L"Starting your installed game…");}else Play();InvalidateRect(window,nullptr,FALSE);}
// Next automatic step after a check / install: newer game, then newer soundtrack, then play. A failure shows one line and plays the installed version.
static void AutoNext(int action,const Completion& r){
 if(!r.success){store->Log("Automatic update stopped: "+Utf8(r.message));SetStage(action==1?L"Couldn't check for updates":action==2?L"The update didn't install":L"Soundtrack update failed",L"Starting the installed version…");message=r.message;autoPlayAt=GetTickCount64()+3000;return;}
 if(action==1&&update.gameAvailable){Work(2);SetStage(L"Downloading "+Wide(update.game["version"])+L"…",MB(update.game["package"]["bytes"].get<uint64_t>()));message=Wide(update.game.value("notes",""));return;}
 if(action<=2&&update.musicAvailable){Work(3);SetStage(L"Updating the soundtrack…");return;}
 if(action==1){SetStage(L"Up to date",L"Starting the game…");autoPlayAt=GetTickCount64()+1000;}
 else{SetStage(L"Update installed",L"Starting the game…");message.clear();store->Log("Update installed; the automatic start follows");autoPlayAt=GetTickCount64()+500;}}
static void Confirm(){
 // A menu choice ends the automatic flow; Play current version during it plays the installed one at once (as before).
 bool wasAuto=autoFlow;autoFlow=false;autoPlayAt=0;
 if(selected==0)Play();
 else if(selected==4){store->cancel=true;playAfter=false;if(busy)SetStage(L"Cancelling…");}
 else if(selected==5){if(busy){closing=true;store->cancel=true;}else if(!child.hProcess)DestroyWindow(window);}
 else if(selected==2){if(busy&&wasAuto){playAfter=true;autoFlow=true;}   // already updating: keep going and play
  else if(update.gameAvailable){playAfter=true;Work(2);SetStage(L"Downloading "+Wide(update.game["version"])+L"…");}else{SetStage(L"No update selected",L"Choose Check for updates first.");}}
 else if(busy){if(wasAuto)autoFlow=true;SetStage(stage.title,stage.detail,stage.key);message=L"Wait for the update to finish, or choose Cancel.";}
 else if(selected==3){Work(4);SetStage(L"Restoring the previous version…");}
 else{Work(selected);SetStage(L"Checking for updates…");}
 InvalidateRect(window,nullptr,FALSE);}
static void Key(UINT key){
 if(GetTickCount64()<inputFrom)return;
 if(Auto()&&key==VK_ESCAPE){Skip();return;}
 if(!menuOpen){menuOpen=true;selected=0;InvalidateRect(window,nullptr,FALSE);return;}   // the first press only opens the menu
 if(key==VK_UP)selected=(selected+Items-1)%Items;else if(key==VK_DOWN)selected=(selected+1)%Items;else if(key==VK_RETURN||key==VK_SPACE)Confirm();
 else if(key==VK_ESCAPE){if(busy){store->cancel=true;playAfter=false;}else selected=0;}
 InvalidateRect(window,nullptr,FALSE);}
static void PollPads(){
 using Poll=DWORD(WINAPI*)(DWORD,XINPUT_STATE*);static HMODULE module=LoadLibraryW(L"xinput1_4.dll");if(!module)module=LoadLibraryW(L"xinput9_1_0.dll");static auto poll=module?(Poll)GetProcAddress(module,"XInputGetState"):nullptr;
 static WORD previous[4]={0,0,0,0};static bool primed[4]={false,false,false,false};if(!poll||child.hProcess||testing)return;
 for(DWORD pad=0;pad<4;pad++){XINPUT_STATE s{};if(poll(pad,&s)!=ERROR_SUCCESS){primed[pad]=false;continue;}
  if(!primed[pad]){primed[pad]=true;previous[pad]=s.Gamepad.wButtons;continue;}   // a button still held from Steam's Play is not a press
  WORD edge=s.Gamepad.wButtons&~previous[pad];previous[pad]=s.Gamepad.wButtons;
  if(edge&XINPUT_GAMEPAD_DPAD_UP)Key(VK_UP);if(edge&XINPUT_GAMEPAD_DPAD_DOWN)Key(VK_DOWN);if(edge&XINPUT_GAMEPAD_A)Key(VK_RETURN);if(edge&XINPUT_GAMEPAD_B)Key(VK_ESCAPE);
  if(edge&(XINPUT_GAMEPAD_X|XINPUT_GAMEPAD_Y|XINPUT_GAMEPAD_START)&&!menuOpen)Key(VK_RETURN);}}
static LRESULT CALLBACK Proc(HWND h,UINT m,WPARAM w,LPARAM l){try{switch(m){
 case WM_PAINT:Paint(h);return 0;
 case WM_ERASEBKGND:return 1;
 case WM_SIZE:InvalidateRect(h,nullptr,FALSE);return 0;
 case WM_KEYDOWN:Key((UINT)w);return 0;
 case WM_LBUTTONUP:{float x,y;if(!menuOpen||!ToLogical(h,(short)LOWORD(l),(short)HIWORD(l),x,y))return 0;   // a click / touch acts only on a menu item
  if(x>=788&&x<=1224&&y>=158&&y<158+Items*58-8){selected=(int)((y-158)/58);if(Auto()&&selected==4)Skip();else Confirm();}InvalidateRect(h,nullptr,FALSE);return 0;}
 case Done:{std::unique_ptr<Completion> r((Completion*)l);if(worker.joinable())worker.join();busy=false;if(r->checked)update=r->info;else if(r->success&&w==2)update.gameAvailable=false;else if(r->success&&w==3)update.musicAvailable=false;Refresh();
  store->Log("Step "+std::to_string((int)w)+(r->success?" done":" failed")+(Auto()?" (automatic flow)":"")+(playAfter?" (play after)":"")+(playNow?" (play now)":""));
  if(closing){DestroyWindow(window);return 0;}
  if(playNow){playNow=playAfter=false;autoFlow=false;Play();return 0;}
  if(Auto()){AutoNext((int)w,*r);return 0;}
  SetStage(r->success?(w==1?(update.gameAvailable?L"Update available":L"Up to date"):w==2?L"Update installed":w==4?L"Previous version selected":L"Done"):L"That didn't work");message=r->message;
  if(playAfter){playAfter=false;if(w==1||r->success)Play();}return 0;}
 case ProgressMessage:{std::unique_ptr<ProgressData> p((ProgressData*)l);OnProgress(*p);return 0;}
 case WM_TIMER:{
  PollPads();
  while(!testPresses.empty()&&GetTickCount64()>=testPresses.front().first){UINT k=testPresses.front().second;testPresses.erase(testPresses.begin());store->Log("Test press "+std::to_string(k));Key(k);Snapshot(L"auto-press-"+std::to_wstring(k)+L".png");}
  if(Auto()&&autoPlayAt&&!child.hProcess&&!busy&&GetTickCount64()>=autoPlayAt){autoPlayAt=0;Play();}
  if(retryAt&&!child.hProcess&&!busy&&GetTickCount64()>=retryAt){retryAt=0;Play();}
  if(testing&&!evidence.empty()&&stage.title!=noted){noted=stage.title;std::ofstream(evidence/L"auto-status.txt",std::ios::app)<<GetTickCount64()<<" "<<Utf8(stage.title)<<" | "<<Utf8(stage.detail)<<"\n";Snapshot(L"auto-"+std::to_wstring(++shots)+L".png");}
  static uint64_t midShot=0;if(testing&&stage.bar&&stage.total>0&&stage.done*2>=stage.total&&midShot!=std::hash<std::string>{}(stage.key)){midShot=std::hash<std::string>{}(stage.key);Snapshot(L"auto-"+std::to_wstring(++shots)+L"-half.png");}
  if(child.hProcess)WatchChild();
  if(busy||(child.hProcess&&!started)||autoPlayAt)InvalidateRect(h,nullptr,FALSE);   // the moving band
  return 0;}
 case WM_CLOSE:if(busy){closing=true;store->cancel=true;}else if(!child.hProcess)DestroyWindow(h);return 0;
 case WM_DESTROY:PostQuitMessage(0);return 0;}}
 catch(const std::exception& e){store->Log(std::string("Window error: ")+e.what());SetStage(L"Something went wrong",Wide(e.what()));menuOpen=true;ShowWindow(h,SW_SHOW);InvalidateRect(h,nullptr,FALSE);}
 return DefWindowProcW(h,m,w,l);}
// The launcher updates itself from the game releases. A game release carries the newest launcher (Launcher/SevenLauncher.exe and
// Launcher/launcher.json {"build":N}); when the installed game's is newer than this one and its SHA-256 matches the installed release's signed
// manifest, this exe is renamed to .old (Windows lets a running exe be renamed), the new one copied in its place and started with the same
// command line. QF59: this process then WAITS for the new launcher and exits with its code (Steam / Proton end the session when the process
// they started exits). The .old file is removed on the next start. (The game usually swaps the launcher first: LauncherSwap.cs.)
static int SelfUpdate(const fs::path& exe){
 std::error_code ec;fs::remove(fs::path(exe.wstring()+L".old"),ec);
 if(!store->Installed())return -1;
 auto dir=store->GamePath().parent_path()/L"Launcher";auto info=dir/L"launcher.json",next=dir/LauncherExe;
 if(!fs::is_regular_file(info)||!fs::is_regular_file(next))return -1;
 int build=0;try{build=json::parse(Read(info,4096)).value("build",0);}catch(...){return -1;}
 if(build<=LauncherBuild)return -1;
 std::string want;for(auto& f:store->state["game"]["manifest"]["files"])if(f.value("path","")==std::string("Launcher/")+Utf8(LauncherExe))want=f.value("sha256","");
 auto have=Hash(next);if(want.empty()||want.size()!=have.size()||_stricmp(want.c_str(),have.c_str())!=0){store->Log("Launcher update skipped: the shipped launcher does not match its signed manifest");return -1;}
 if(_stricmp(Hash(exe).c_str(),have.c_str())==0)return -1;   // already this launcher (a release whose launcher.json overstates its build: no restart loop)
 auto old=fs::path(exe.wstring()+L".old");
 if(!MoveFileExW(exe.c_str(),old.c_str(),MOVEFILE_REPLACE_EXISTING)){store->Log("Launcher update skipped: cannot rename the running launcher");return -1;}
 if(!CopyFileW(next.c_str(),exe.c_str(),TRUE)){MoveFileExW(old.c_str(),exe.c_str(),MOVEFILE_REPLACE_EXISTING);store->Log("Launcher update failed: copy; the old launcher was put back");return -1;}
 store->Log("Launcher updated itself to build "+std::to_string(build)+"; starting it and waiting for it");store.reset();
 std::wstring command=GetCommandLineW();STARTUPINFOW si{sizeof(si)};PROCESS_INFORMATION pi{};
 if(!CreateProcessW(exe.c_str(),command.data(),nullptr,nullptr,FALSE,0,nullptr,exe.parent_path().c_str(),&si,&pi))throw std::runtime_error("The launcher updated itself; start it again");
 CloseHandle(pi.hThread);WaitForSingleObject(pi.hProcess,INFINITE);DWORD code=0;GetExitCodeProcess(pi.hProcess,&code);CloseHandle(pi.hProcess);return (int)code;}
int WINAPI wWinMain(HINSTANCE instance,HINSTANCE,PWSTR,int show){try{
 wchar_t path[32768];GetModuleFileNameW(nullptr,path,32768);fs::path root=fs::path(path).parent_path();bool managed=false;
 int argc=0;auto argv=CommandLineToArgvW(GetCommandLineW(),&argc);
 for(int i=1;i<argc;i++){std::wstring a=argv[i];if(a==L"--manage")managed=true;else if(a==L"--startup-check")testing=managed=true;else if(a==L"--auto-check")testing=true;else if(i+1<argc){if(a==L"--root")root=argv[++i];else if(a==L"--test-save")testSave=argv[++i];else if(a==L"--evidence")evidence=argv[++i];else if(a==L"--catalog")catalog=Utf8(argv[++i]);else if(a==L"--test-press"){std::wstring v=argv[++i];auto c=v.find(L':');std::wstring k=c==std::wstring::npos?L"down":v.substr(c+1);testPresses.push_back({GetTickCount64()+(uint64_t)_wtoi(v.c_str()),k==L"up"?VK_UP:k==L"a"?VK_RETURN:k==L"b"?VK_ESCAPE:VK_DOWN});}}}
 LocalFree(argv);
 if(testing&&(testSave.empty()||evidence.empty()))throw std::runtime_error("Startup fixtures require isolated saves and evidence");
 if(!testing&&!testPresses.empty())throw std::runtime_error("Test presses require the isolated startup check");
 if(!testing&&catalog!=CatalogURL)throw std::runtime_error("A test catalog requires the isolated startup check");
 store=std::make_unique<Store>(root,testing,testSave);if(!store->Installed())throw std::runtime_error("Extract the complete starter package before launching");
 store->Log("Launcher build "+std::to_string(LauncherBuild)+" started");
 int relaunched=SelfUpdate(fs::path(path));if(relaunched>=0)return relaunched;
 cover=root/L"Seven-Cover.png";Gdiplus::GdiplusStartupInput input;ULONG_PTR token;Gdiplus::GdiplusStartup(&token,&input,nullptr);
 WNDCLASSW wc{};wc.hInstance=instance;wc.lpfnWndProc=Proc;wc.hIcon=LoadIconW(instance,MAKEINTRESOURCEW(1));wc.lpszClassName=L"SevenLauncher";wc.hCursor=LoadCursor(nullptr,IDC_ARROW);RegisterClassW(&wc);
 // 1280x800 client (the Steam Deck's screen), smaller on a smaller desktop; the screen is drawn scaled to whatever size the window has.
 RECT work{};SystemParametersInfoW(SPI_GETWORKAREA,0,&work,0);float fit=std::min(1.f,std::min((work.right-work.left)*0.92f/W,(work.bottom-work.top)*0.88f/H));if(fit<=0)fit=1;
 RECT want{0,0,(LONG)(W*fit),(LONG)(H*fit)};DWORD style=WS_OVERLAPPED|WS_CAPTION|WS_SYSMENU|WS_MINIMIZEBOX;AdjustWindowRect(&want,style,FALSE);
 window=CreateWindowW(wc.lpszClassName,L"7: The Observer",style,CW_USEDEFAULT,CW_USEDEFAULT,want.right-want.left,want.bottom-want.top,nullptr,nullptr,instance,nullptr);
 store->progress=[](const std::string& s,uint64_t done,uint64_t total){static uint64_t last=0;static std::string lastKey;auto now=GetTickCount64();if(now-last<100&&done!=total&&s==lastKey)return;last=now;lastKey=s;PostMessageW(window,ProgressMessage,0,(LPARAM)new ProgressData{s,done,total});};
 Refresh();SetTimer(window,1,100,nullptr);inputFrom=GetTickCount64()+400;
 if(!managed){autoFlow=true;Work(1);SetStage(L"Checking for updates…");}else{menuOpen=true;SetStage(L"Ready");}
 if(testing&&managed){Snapshot();Play();}else if(!testing)ShowWindow(window,show);
 MSG msg;while(GetMessageW(&msg,nullptr,0,0)>0){TranslateMessage(&msg);DispatchMessageW(&msg);}
 if(worker.joinable()){store->cancel=true;worker.join();}backdrop.reset();family.reset();Gdiplus::GdiplusShutdown(token);return 0;}
 catch(const std::exception& e){MessageBoxW(nullptr,Wide(e.what()).c_str(),L"7: The Observer launcher",MB_OK|MB_ICONERROR);return 1;}}
