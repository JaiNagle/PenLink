# PenLink wire protocol (version 2)

All integers and floats are **little-endian**. Ports:

| Port  | Transport | Use |
|-------|-----------|-----|
| 47800 | TCP (loopback, via `adb reverse`) | USB connection |
| 47800 | UDP | Wi-Fi connection |
| 47801 | UDP | Wi-Fi discovery |

## Framing

- **TCP (USB):** every message is prefixed with a `u16` byte length.
- **UDP (Wi-Fi):** one message per datagram. Every datagram from the phone ends with an 8-byte pairing tag (see Pairing).

The first byte of every message is its `type`.

## Messages

### `1` PEN (phone → PC), 32 bytes

| Offset | Type | Field |
|-------:|------|-------|
| 0  | u8  | type = 1 |
| 1  | u8  | flags: bit0 inContact, bit1 inRange, bit2 barrel (side button), bit3 eraser |
| 2  | u16 | seq (wraps; UDP receivers drop packets older than the last seen) |
| 4  | u64 | timestamp, µs, phone monotonic clock |
| 12 | f32 | x, 0–1 across the active area (left → right) |
| 16 | f32 | y, 0–1 across the active area (top → bottom) |
| 20 | f32 | pressure, 0–1 |
| 24 | i16 | tiltX, degrees −90…90 (+ = top of pen leans right) |
| 26 | i16 | tiltY, degrees −90…90 (+ = top of pen leans toward the user) |
| 28 | u16 | rotation, degrees 0–359 |
| 30 | u16 | reserved (0) |

`inRange` without `inContact` means hovering. Neither flag means the pen left the surface.

### `2` HELLO (phone → PC), 8 bytes

`u8 type=2, u8 version=2, u16 reserved, u16 widthPx, u16 heightPx` (size of the phone's active area).

### `3` PING (phone → PC) and `5` PONG (PC → phone), 12 bytes

`u8 type, u8 reserved, u16 seq, u64 phoneTimestampUs`. The PC sends the same bytes back with type 5. The phone shows the round-trip time.

### `4` CONFIG (PC → phone), 8 bytes

`u8 type=4, u8 reserved, u16 reserved, f32 aspect` (width ÷ height of the mapped monitor). The phone fits its active area to this aspect ratio, so circles stay round.

### `6` AUTH_FAILED (PC → phone, Wi-Fi only), 4 bytes

`u8 type=6, 3 × reserved`. Sent at most once a second to a sender whose tag doesn't verify.

### Discovery (UDP 47801)

The phone broadcasts the ASCII bytes `PLNK?` (or sends them straight to a PC address the user typed in). The PC replies to the sender with `PLNK!`, then `u16 port`, then an 8-byte random **nonce**. The PC makes a new nonce for every discovery request.

## Pairing (Wi-Fi only)

The PC shows a 6-digit pairing code, which the user types into the phone. Both sides derive:

```
key = SHA-256( UTF-8("PenLink pairing v1:" + code) )
tag = first 8 bytes of HMAC-SHA256( key, nonce ‖ message )
```

The phone appends `tag` to every message it sends. The PC drops any datagram whose tag doesn't verify against the nonce it gave that address, and replies with AUTH_FAILED. USB needs no tag: its listener accepts loopback connections only, which `adb reverse` provides.

Test vector: code `123456`, nonce `00 01 02 03 04 05 06 07`, and the PEN message below give the tag `52 84 0A AA E5 16 FE 4C`.

## Test vector

A PEN message with flags = 0x03, seq = 0x0102, timestamp = 1 000 000, x = 0.5, y = 0.25, pressure = 0.75, tiltX = −10, tiltY = 20 and rotation = 90 encodes as:

```
01 03 02 01 40 42 0F 00 00 00 00 00 00 00 00 3F
00 00 80 3E 00 00 40 3F F6 FF 14 00 5A 00 00 00
```

Both apps' unit tests check this vector.
