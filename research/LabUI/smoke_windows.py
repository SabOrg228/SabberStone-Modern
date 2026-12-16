"""Check the frozen server and CLI using the same two decks without a match."""

import json
import os
from pathlib import Path
import subprocess
import sys
import time
from urllib.request import build_opener, ProxyHandler, Request


def smoke(console, backend):
    env = dict(os.environ, PATH=os.environ["SystemRoot"] + r"\System32")
    form = json.loads(Path(__file__).with_name("experiment.example.json").read_bytes())
    form["config"]["A"]["Policy"] = "silverfish"
    config = Path("smoke.json")
    config.write_text(json.dumps(form["config"]))
    cli = json.loads(subprocess.check_output(
        [console, "--lab", config, "--check"], env=env, timeout=90
    ))
    opener = build_opener(ProxyHandler({}))
    with subprocess.Popen(
        [backend, "--no-browser", "--desktop"], stdin=subprocess.PIPE,
        stdout=subprocess.PIPE, env=env, text=True
    ) as server:
        try:
            url, token = server.stdout.readline().strip().removeprefix("Open ").split("#")
            if not url.startswith("http://127.0.0.1:"):
                raise RuntimeError("Unexpected server address")
            for asset in ("", "app.js", "style.css", "tournament.example.json"):
                with opener.open(url + asset, timeout=10) as response:
                    content = response.read()
                    if not content:
                        raise RuntimeError("Empty asset " + asset)
                    if not asset and b'class="desktop"' not in content:
                        raise RuntimeError("Desktop layout missing")

            def post(action, data):
                req = Request(url + action, json.dumps(data).encode(),
                              {"Origin": url.rstrip("/"), "X-Lab": token})
                with opener.open(req, timeout=10) as response:
                    return json.load(response)

            state = post("check", form)
            deadline = time.monotonic() + 90
            while state["busy"] and time.monotonic() < deadline:
                time.sleep(0.1)
                state = post("state", {})
            if state["phase"] != "Checked" or state["check"]["Match"] != cli["Match"]:
                raise RuntimeError(state.get("error", "Deck checks disagree"))
            print("CLI and desktop deck checks agree.")
        finally:
            server.stdin.close()
            try:
                server.wait(timeout=10)
            except subprocess.TimeoutExpired:
                server.kill()
                raise
            if server.returncode:
                raise RuntimeError("Server shutdown failed")


if __name__ == "__main__":
    smoke(*sys.argv[1:])
