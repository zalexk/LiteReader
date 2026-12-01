# -*- coding: utf-8 -*-
"""Resize diagnostic: detect whether the app's UI thread hangs inside SetWindowPos,
and whether EnforceAspectRatio loops. Usage:
  python tools/resize_probe.py <exe> <pdf> [w] [h]
"""
import ctypes
import ctypes.wintypes as wt
import os
import shutil
import subprocess
import sys
import time

user32 = ctypes.windll.user32
kernel32 = ctypes.windll.kernel32

WNDENUMPROC = ctypes.WINFUNCTYPE(wt.BOOL, wt.HWND, wt.LPARAM)
WM_CLOSE = 0x0010


def find_window(pid):
    found = []

    def cb(hwnd, _lparam):
        owner = wt.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(owner))
        if owner.value == pid and user32.IsWindowVisible(hwnd):
            found.append(hwnd)
        return True

    user32.EnumWindows(WNDENUMPROC(cb), 0)
    return found[0] if found else 0


def describe(hwnd):
    rect = wt.RECT()
    user32.GetWindowRect(hwnd, ctypes.byref(rect))
    buf = ctypes.create_unicode_buffer(256)
    user32.GetWindowTextW(hwnd, buf, 256)
    cls = ctypes.create_unicode_buffer(256)
    user32.GetClassNameW(hwnd, cls, 256)
    return "%s %s %dx%d+%d+%d" % (cls.value, buf.value,
                                  rect.right - rect.left, rect.bottom - rect.top,
                                  rect.left, rect.top)


def diag_log(exe):
    return os.path.join(os.path.dirname(os.path.abspath(exe)), ".cache", "diag.log")


def read_log(path):
    try:
        with open(path, "rb") as f:
            data = f.read().decode("utf-8", "replace")
        return data.splitlines()
    except IOError:
        return []


def main():
    exe = os.path.abspath(sys.argv[1])
    pdf = os.path.abspath(sys.argv[2])
    w = int(sys.argv[3]) if len(sys.argv) > 3 else 1600
    h = int(sys.argv[4]) if len(sys.argv) > 4 else 600

    test_dir = os.path.join(os.path.dirname(exe), "apptest")
    if os.path.isdir(test_dir):
        shutil.rmtree(test_dir, ignore_errors=True)
    os.makedirs(test_dir)
    test_exe = os.path.join(test_dir, "LiteReader.exe")
    shutil.copy2(exe, test_exe)
    shutil.copy2(pdf, os.path.join(test_dir, "doc.pdf"))

    env = dict(os.environ)
    env["LITEREADER_DIAG"] = "1"
    proc = subprocess.Popen([test_exe, os.path.join(test_dir, "doc.pdf")], env=env)

    hwnd = 0
    for _ in range(100):
        time.sleep(0.1)
        hwnd = find_window(proc.pid)
        if hwnd:
            break
    if not hwnd:
        print("no window")
        proc.kill()
        return 1
    time.sleep(2.0)
    log_path = diag_log(test_exe)
    print("window:", describe(hwnd))
    print("diag lines before:", len(read_log(log_path)))
    before = read_log(log_path)[-3:]

    t0 = time.time()
    user32.SetWindowPos(hwnd, 0, 0, 0, w, h, 0x0002 | 0x0004 | 0x0010)
    cost = time.time() - t0
    print("SetWindowPos cost: %.1f ms" % (cost * 1000))
    time.sleep(1.0)
    after = read_log(log_path)
    print("diag lines after:", len(after))
    print("window after:", describe(hwnd))
    print("--- last 6 diag lines:")
    for line in after[-6:]:
        print("   ", line)
    for line in before:
        print("before:", line)
    user32.PostMessageW(hwnd, WM_CLOSE, 0, 0)
    try:
        proc.wait(timeout=5)
    except subprocess.TimeoutExpired:
        proc.kill()
    return 0


if __name__ == "__main__":
    sys.exit(main())
