"""Pretends to be the phone app over Wi-Fi, for testing the Windows app without a phone.

    python tools/fake_phone.py 123456            # correct code: hovers the pen in a small circle
    python tools/fake_phone.py 000000 --expect-reject

Only sends hover (no contact), so it never clicks anything. Talks to 127.0.0.1 unless --host is given."""
import argparse, hashlib, hmac, math, socket, struct, sys, time

ap = argparse.ArgumentParser()
ap.add_argument("code")
ap.add_argument("--host", default="127.0.0.1")
ap.add_argument("--expect-reject", action="store_true")
a = ap.parse_args()

key = hashlib.sha256(f"PenLink pairing v1:{a.code}".encode()).digest()
s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
s.settimeout(1.0)

s.sendto(b"PLNK?", (a.host, 47801))
reply, _ = s.recvfrom(64)
assert reply[:5] == b"PLNK!", reply
port = struct.unpack_from("<H", reply, 5)[0]
nonce = reply[7:15]
print(f"discovered port {port}, nonce {nonce.hex()}")

def sign(msg):
    return msg + hmac.new(key, nonce + msg, hashlib.sha256).digest()[:8]

got = {}
for i in range(120):
    t = i / 120 * 2 * math.pi
    flags = 0x02 if i < 119 else 0x00  # hovering, then leave range
    msg = struct.pack("<BBHQfffhhHH", 1, flags, i, int(time.monotonic() * 1e6),
                      0.5 + 0.05 * math.cos(t), 0.5 + 0.05 * math.sin(t), 0.0, 0, 0, 0, 0)
    s.sendto(sign(msg), (a.host, port))
    if i % 20 == 0:
        s.sendto(sign(struct.pack("<BBHQ", 3, 0, i, 42)), (a.host, port))  # ping
    try:
        s.settimeout(0.005)
        while True:
            r, _ = s.recvfrom(64)
            got[r[0]] = got.get(r[0], 0) + 1
    except socket.timeout:
        pass
    time.sleep(0.008)

names = {4: "CONFIG", 5: "PONG", 6: "AUTH_FAILED"}
print("replies:", {names.get(k, k): v for k, v in got.items()})
ok = (6 in got and 5 not in got) if a.expect_reject else (5 in got and 4 in got and 6 not in got)
print("PASS" if ok else "FAIL")
sys.exit(0 if ok else 1)
