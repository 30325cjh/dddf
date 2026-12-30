from __future__ import annotations
import asyncio, ctypes, io, math, os, queue, secrets, socket, sys, threading, tkinter as tk
from pathlib import Path
from tkinter import ttk, messagebox
import mss
import qrcode
from PIL import Image, ImageTk
from aiohttp import WSMsgType, web

def resource_path(name):
    base = Path(getattr(sys, "_MEIPASS", Path(__file__).resolve().parent))
    return base / name

def local_ip():
    s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    try:
        s.connect(("192.0.2.1", 9))
        ip = s.getsockname()[0]
        if not ip.startswith("127."): return ip
    except OSError: pass
    finally: s.close()
    return "127.0.0.1"

def free_port():
    s = socket.socket()
    try:
        s.bind(("0.0.0.0", 8765))
        return 8765
    except OSError:
        s.bind(("0.0.0.0", 0))
        return s.getsockname()[1]
    finally: s.close()

class Mouse:
    def __init__(self):
        if os.name != "nt": raise RuntimeError("DrawPad은 Windows에서 실행해야 합니다.")
        self.u = ctypes.windll.user32
        try: self.u.SetProcessDPIAware()
        except Exception: pass
        with mss.mss() as sct:
            if len(sct.monitors) < 2: raise RuntimeError("화면을 캡처할 수 없습니다.")
            self.monitor = dict(sct.monitors[1])
        self.left = int(self.monitor["left"])
        self.top = int(self.monitor["top"])
        self.w = int(self.monitor["width"])
        self.h = int(self.monitor["height"])
        self.down = False
        self.lock = threading.Lock()
    def update(self, x, y, down):
        if not math.isfinite(x) or not math.isfinite(y): return
        x = max(0, min(self.w - 1, round(x * (self.w - 1))))
        y = max(0, min(self.h - 1, round(y * (self.h - 1))))
        with self.lock:
            self.u.SetCursorPos(self.left + x, self.top + y)
            if down and not self.down:
                self.u.mouse_event(0x0002, 0, 0, 0, 0); self.down = True
            elif not down and self.down:
                self.u.mouse_event(0x0004, 0, 0, 0, 0); self.down = False
    def release(self):
        with self.lock:
            if self.down:
                self.u.mouse_event(0x0004, 0, 0, 0, 0); self.down = False

class Server:
    def __init__(self, token, port, mouse, statuses):
        self.token, self.port, self.mouse, self.statuses = token, port, mouse, statuses
        self.ready = threading.Event(); self.error = None; self.loop = None; self.runner = None
    async def page(self, req):
        if req.query.get("token") != self.token: raise web.HTTPForbidden()
        return web.FileResponse(resource_path("web/index.html"))
    def capture_jpeg(self):
        # The same monitor rectangle is used for both the preview and pen coordinates.
        with mss.mss() as sct:
            shot = sct.grab(self.mouse.monitor)
            frame = Image.frombytes("RGB", shot.size, shot.rgb)
        max_width = 1440
        if frame.width > max_width:
            new_height = max(1, round(frame.height * max_width / frame.width))
            frame = frame.resize((max_width, new_height), Image.Resampling.BILINEAR)
        out = io.BytesIO()
        frame.save(out, format="JPEG", quality=62, optimize=True)
        return out.getvalue()
    async def stream_screen(self, ws):
        try:
            while not ws.closed:
                frame = await asyncio.to_thread(self.capture_jpeg)
                await ws.send_bytes(frame)
                await asyncio.sleep(0.10)  # about 10 preview frames per second
        except asyncio.CancelledError:
            raise
        except (ConnectionError, RuntimeError):
            pass
        except Exception as e:
            self.statuses.put("화면 전송 오류: " + str(e))
    async def ws_handler(self, req):
        if req.query.get("token") != self.token: raise web.HTTPForbidden()
        ws = web.WebSocketResponse(heartbeat=20, max_msg_size=4096)
        await ws.prepare(req)
        self.mouse.release()
        self.statuses.put("아이패드 연결됨 · PC 화면 전송 중")
        await ws.send_json({"type":"ready","screen":{"width":self.mouse.w,"height":self.mouse.h}})
        stream_task = asyncio.create_task(self.stream_screen(ws))
        try:
            async for msg in ws:
                if msg.type == WSMsgType.TEXT:
                    try: data = msg.json()
                    except ValueError: continue
                    if not isinstance(data, dict) or data.get("type") != "pointer": continue
                    try: self.mouse.update(float(data["x"]), float(data["y"]), bool(data.get("down", False)))
                    except (KeyError, TypeError, ValueError): continue
        finally:
            stream_task.cancel()
            try: await stream_task
            except asyncio.CancelledError: pass
            self.mouse.release()
            self.statuses.put("연결 대기 중 · 아이패드로 QR 코드를 스캔하세요")
        return ws
    async def start_async(self):
        app = web.Application()
        app.router.add_get("/", self.page); app.router.add_get("/ws", self.ws_handler)
        self.runner = web.AppRunner(app, access_log=None)
        await self.runner.setup()
        await web.TCPSite(self.runner, "0.0.0.0", self.port).start()
        self.ready.set()
        self.statuses.put("서버 준비 완료 · QR 코드를 스캔하세요")
    def thread_main(self):
        self.loop = asyncio.new_event_loop(); asyncio.set_event_loop(self.loop)
        try:
            self.loop.run_until_complete(self.start_async())
            self.loop.run_forever()
        except BaseException as e:
            self.error = e; self.ready.set()
        finally:
            if self.runner: self.loop.run_until_complete(self.runner.cleanup())
            self.mouse.release(); self.loop.close()
    def start(self):
        threading.Thread(target=self.thread_main, daemon=True).start()
        if not self.ready.wait(10): raise RuntimeError("로컬 서버 시작 시간 초과")
        if self.error: raise RuntimeError(str(self.error))
    def stop(self):
        if self.loop and self.loop.is_running(): self.loop.call_soon_threadsafe(self.loop.stop)
        self.mouse.release()

class App:
    def __init__(self, root):
        self.root = root; root.title("DrawPad · iPad 무선 그림 태블릿"); root.resizable(False, False)
        root.protocol("WM_DELETE_WINDOW", self.close)
        self.statuses = queue.Queue(); self.mouse = Mouse()
        self.token = secrets.token_urlsafe(24); self.port = free_port()
        self.url = "http://" + local_ip() + ":" + str(self.port) + "/?token=" + self.token
        self.server = Server(self.token, self.port, self.mouse, self.statuses)
        box = ttk.Frame(root, padding=18); box.grid()
        ttk.Label(box, text="DrawPad", font=("Segoe UI", 20, "bold")).grid(pady=(0,4))
        ttk.Label(box, text="PC 화면을 iPad에 띄우고 펜으로 조작합니다.").grid(pady=(0,10))
        qr = qrcode.QRCode(box_size=7, border=3); qr.add_data(self.url); qr.make(fit=True)
        im = qr.make_image(fill_color="black", back_color="white").convert("RGB")
        im.thumbnail((270,270), Image.Resampling.LANCZOS)
        self.qr = ImageTk.PhotoImage(im); ttk.Label(box, image=self.qr).grid(pady=(0,10))
        ttk.Label(box, text="1. PC와 iPad를 같은 Wi-Fi에 연결\\n2. iPad 카메라로 QR 스캔 후 Safari에서 열기\\n3. PC 화면이 iPad에 표시되면 Apple Pencil로 조작", justify="center").grid(pady=(0,8))
        ttk.Label(box, text="펜 접촉 = 왼쪽 클릭 · 누른 채 이동 = 드래그 · 펜을 떼면 해제", font=("Segoe UI",9,"bold")).grid(pady=(0,8))
        ttk.Label(box, text=self.url, wraplength=380, justify="center").grid(pady=(0,8))
        self.status = tk.StringVar(value="서버 시작 중…")
        ttk.Label(box, textvariable=self.status, foreground="#176b3a").grid()
        self.server.start(); root.after(250, self.poll)
    def poll(self):
        try:
            while True: self.status.set(self.statuses.get_nowait())
        except queue.Empty: pass
        if self.root.winfo_exists(): self.root.after(250, self.poll)
    def close(self):
        self.server.stop(); self.root.destroy()

def main():
    try:
        root = tk.Tk(); App(root); root.mainloop()
    except Exception as e:
        try:
            r = tk.Tk(); r.withdraw(); messagebox.showerror("DrawPad", str(e)); r.destroy()
        except Exception: print("DrawPad error:", e)

if __name__ == "__main__": main()
