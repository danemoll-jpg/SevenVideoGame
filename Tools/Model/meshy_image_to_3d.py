"""QF64: Dan's vehicle / creature references -> Meshy image-to-3D -> GLB.

    python Tools/Model/meshy_image_to_3d.py [--only name ...] [--force]

Reads Art/Reference/vehicles/<name>.png, sends it to Meshy image-to-3D (textured, PBR) with the item's brief from
TODO.md QF64 as the texture guidance, waits, and downloads Art/Source/qf64/<name>/<name>_meshy.glb (+ the thumbnail
and a task.json with the task id / settings - never the key).
The key comes ONLY from the MESHY_API_KEY environment variable (Windows user env); it is never printed or written.
"""
import argparse, base64, json, os, sys, time, urllib.request, urllib.error

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
REF = os.path.join(ROOT, "Art", "Reference", "vehicles")
OUT = os.path.join(ROOT, "Art", "Source", "qf64")
API = "https://api.meshy.ai/openapi/v1/image-to-3d"

STYLE = ("retro-futurist sci-fi game asset, clean hard-surface model, smooth panels and visible seams, matte grey and silver "
         "materials with subtle glowing white accent strips, strictly monochrome greys")

BRIEFS = {
    "tunneler_rig": "A massive heavy mining hover rig with a huge spiral drill cone on the front, thick armored riveted plating, two tall exhaust stacks, an operator saddle with levers behind the drill, glowing hover pods underneath",
    "scree_bike": "A rugged miners' utility hover bike for a four-armed rider with four separate handlebar grips (two upper, two lower), cargo crate, roll cage, a single big headlight, glowing hover pads",
    "viper_bike": "An intimidating armored hover bike for a desert warlord, angular wedge armor, a banner pole with a pennant, spiked guards, scaled armor panels, glowing slit-eye headlights",
    "nela_skimmer": "A graceful alien hover skimmer like a manta ray, smooth organic curves, a single open seat, soft glowing lines across a pale hull",
    "ratwing_jet": "A smuggler's getaway hover jet built from scavenged parts, a padlocked cargo pod behind the cramped open cockpit, a pointed nose, a big glowing engine at the back",
    "panther_pod": "A tiny sleek hover pod for a black cat shaped like a luxurious round cat bed with a plush cushion inside, small tail fins, a curved windscreen, glowing hover rings underneath, glossy black shell",
    "wormmaster_sled": "An underground beast-tamer's heavy armored hover sled with three round pulse-emitter dishes at the front, a raised operator seat at the back, glowing hover pads",
    "mars_tandem": "A tandem hover bike for two riders made of rough carved stone slabs and iron, two seats one behind the other, two handlebars, an open roll frame, glowing hover pads",
    "venus_flyer": "A small graceful alien flying creature, four delicate translucent dragonfly wings, a slender body, a long curled tail, big gentle eyes, two antennae, soft pale skin",
    "elarim_glider": "A garden glider grown from living twisted vines, large pale petals and leaves, polished wood, hanging glowing seed-pod lanterns underneath",
    "cetacean_aquarium": "A big clear glass water tank on a hover chassis, metal bands around the glass, water inside, small fins, a pump unit at the back, glowing hover pads underneath",
    "machinist_rig": "A converted factory cart repair rig, riveted iron box body, a big padded driver's seat, pressure gauges and valve wheels, pipes, a mechanical claw arm, tools, round headlights, glowing hover pads",
}


def key():
    k = os.environ.get("MESHY_API_KEY")
    if not k and sys.platform == "win32":
        import winreg
        try:
            with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment") as h:
                k = winreg.QueryValueEx(h, "MESHY_API_KEY")[0]
        except OSError:
            k = None
    if not k:
        sys.exit("MESHY_API_KEY is not set")
    return k


def call(method, url, body=None):
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(url, data=data, method=method,
                                 headers={"Authorization": "Bearer " + key(), "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=120) as r:
            return json.loads(r.read().decode())
    except urllib.error.HTTPError as e:
        raise RuntimeError(f"{method} {url.split('?')[0]} -> HTTP {e.code}: {e.read().decode()[:400]}")


def fetch(url, path):
    with urllib.request.urlopen(url, timeout=300) as r, open(path, "wb") as f:
        f.write(r.read())


def start(name):
    with open(os.path.join(REF, name + ".png"), "rb") as f:
        uri = "data:image/png;base64," + base64.b64encode(f.read()).decode()
    body = {"image_url": uri, "ai_model": "latest", "should_texture": True, "enable_pbr": True,
            "should_remesh": True, "topology": "triangle", "target_polycount": 60000,
            "texture_prompt": (BRIEFS[name] + ". " + STYLE)[:600]}
    return call("POST", API, body)["result"], body


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", nargs="*")
    ap.add_argument("--force", action="store_true")
    a = ap.parse_args()
    names = a.only or list(BRIEFS)
    tasks = {}
    for n in names:
        d = os.path.join(OUT, n)
        os.makedirs(d, exist_ok=True)
        glb = os.path.join(d, n + "_meshy.glb")
        if os.path.exists(glb) and not a.force:
            print(n, "already there"); continue
        tj = os.path.join(d, "task.json")
        if os.path.exists(tj) and not a.force:
            tid = json.load(open(tj))["task_id"]
            print(n, "resuming", tid)
        else:
            tid, body = start(n)
            body.pop("image_url")
            json.dump({"task_id": tid, "image": n + ".png", "settings": body}, open(tj, "w"), indent=1)
            print(n, "started", tid)
        tasks[n] = tid
    pending = dict(tasks)
    while pending:
        time.sleep(20)
        for n, tid in list(pending.items()):
            try:
                t = call("GET", f"{API}/{tid}")
            except RuntimeError as e:
                print(n, "poll error", e); continue
            st = t.get("status")
            if st == "SUCCEEDED":
                d = os.path.join(OUT, n)
                fetch(t["model_urls"]["glb"], os.path.join(d, n + "_meshy.glb"))
                if t.get("thumbnail_url"):
                    fetch(t["thumbnail_url"], os.path.join(d, n + "_meshy_thumb.png"))
                print(n, "DONE"); del pending[n]
            elif st in ("FAILED", "CANCELED", "EXPIRED"):
                print(n, st, (t.get("task_error") or {}).get("message")); del pending[n]
            else:
                print(n, st, t.get("progress"), flush=True)
    print("ALL DONE")


if __name__ == "__main__":
    main()
