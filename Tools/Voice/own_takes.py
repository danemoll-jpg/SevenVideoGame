"""QF70 (1): Dan's own takes - lines no voice tool may re-generate (list in own_takes.json)."""
import json, os

_F = os.path.join(os.path.dirname(os.path.abspath(__file__)), "own_takes.json")
OWN = set(json.load(open(_F, encoding="utf-8"))["takes"]) if os.path.exists(_F) else set()


def protected(line_id):
    """True for a line whose game file is Dan's own take (skip it, with a message)."""
    if line_id in OWN:
        print(f"  {line_id}: Dan's own take (Tools/Voice/own_takes.json) - never re-generated, skipped")
        return True
    return False
