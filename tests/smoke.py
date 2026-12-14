"""Exercise the actual staged/installed app with a blank user profile and minimal PATH."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import threading
import time

import httpx


def smoke(stage, profile):
    engine = stage / "engine"
    python = engine / "python/python.exe"
    system = os.environ["SystemRoot"]
    env = dict(os.environ, CLIPPED_UP_WORKSPACE=str(profile),
               PATH=f"{system}\\System32;{system}", PYTHONPATH="Z:\\missing")
    for key in list(env):
        if key.endswith(("_API_KEY", "_TOKEN")):
            del env[key]
    assert not (engine / "workspace_state").exists()
    assert not (engine / "workspace_data").exists()
    subprocess.run([python, "-B", "-c",
                    "import cv2,numpy,piper_tts,sherpa_onnx,tokenizers,onnx_asr,onnxruntime,yt_dlp,sentencepiece;"
                    "from backend.config import FFMPEG_BIN,FFPROBE_BIN,ROOT_DIR;from pathlib import Path;"
                    "assert all(Path(p).parent==ROOT_DIR/'bin' for p in [FFMPEG_BIN,FFPROBE_BIN])"],
                   env=env, cwd=profile, check=True, timeout=90)
    sample = profile / "sample.mp4"
    subprocess.run([engine / "bin/ffmpeg.exe", "-loglevel", "error", "-f", "lavfi", "-i",
                    "testsrc2=s=320x240:r=24:d=1", "-c:v", "libx264", sample], env=env, check=True, timeout=20)
    host = subprocess.Popen([python, "-B", "-X", "utf8", "-u", "host.py"], env=env, cwd=engine,
                            stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, encoding="utf-8")
    deadline = threading.Timer(150, host.kill)
    deadline.start()
    try:
        url = host.stdout.readline().strip()
        assert url.startswith("http://127.0.0.1:"), url
        print("PASS: host started", flush=True)
        with httpx.Client(base_url=url, timeout=60, trust_env=False) as client:
            assert "Clipped Up" in client.get("/").raise_for_status().text
            assert "save-before-close" in client.get("/static/js/app.js").raise_for_status().text
            boot = client.get("/api/bootstrap").raise_for_status().json()
            assert boot["settings"]["ffmpeg_ready"] and boot["library"]["sfx"]
            assert not boot["library"]["videos"] and not boot["exports"]
            result = client.post("/api/videos/upload", files={"files": ("sample.mp4", sample.read_bytes(), "video/mp4")})
            source = result.raise_for_status().json()["videos"][0]["id"]
            edit = {"title": "Windows test", "clips": [{"video_id": source, "end": 0.7}]}
            job = client.post("/api/render", json=edit).raise_for_status().json()["job_id"]
            for _ in range(180):
                state = client.get("/api/jobs/" + job).raise_for_status().json()
                if state["status"] != "running":
                    break
                time.sleep(0.5)
            assert state["status"] == "completed", state
            output = next((profile / "workspace_data/exports").glob("*.mp4"))
            subprocess.run([engine / "bin/ffprobe.exe", "-v", "error", "-show_entries",
                            "stream=codec_name", output], env=env, check=True, timeout=10)
            assert json.loads((profile / "workspace_state/project.json").read_text())["title"] == edit["title"]
            print("PASS: project saved, testing shutdown protocol", flush=True)
            host.stdin.write("\ufeffstatus\nstatus\n")
            host.stdin.flush()
            assert host.stdout.readline().strip() == "idle"
            assert host.stdout.readline().strip() == "idle"
    except Exception:
        if (profile / "studio.log").exists():
            print((profile / "studio.log").read_text("utf-8")[-2400:])
        raise
    finally:
        deadline.cancel()
        host.stdin.close()
        host.wait(timeout=15)
    assert host.returncode == 0
    print("PASS: clean profile, local imports, editor, upload, save, render, probe, shutdown", flush=True)


if __name__ == "__main__":
    with tempfile.TemporaryDirectory(dir=Path(__file__).resolve().parents[1] / ".desktop-build") as profile:
        smoke(Path(sys.argv[1]).resolve(), Path(profile))
