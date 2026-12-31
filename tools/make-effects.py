"""Build the three original non-musical UI sounds from short, filtered noise impulses.
Run with Python 3 and FFmpeg. The resulting MP3s are already included in the project.
"""
import math
import random
import struct
import subprocess
from pathlib import Path

root = Path(__file__).resolve().parents[1] / "GildedWake" / "Sounds"
root.mkdir(parents=True, exist_ok=True)
rate = 44100


def effect(name, bursts, volume=0.53):
    randomizer = random.Random(1762)
    total = int(rate * (max(start + duration for start, duration, *_ in bursts) + 0.05))
    output = [0.0] * total
    for start, duration, attack, cutoff, gain in bursts:
        slow, fast = 0., 0.
        lo = 1 - math.exp(-2 * math.pi * cutoff / rate)
        hi = 1 - math.exp(-2 * math.pi * cutoff * 2.9 / rate)
        for index in range(int(duration * rate)):
            t = index / rate
            x = randomizer.uniform(-1., 1.)
            slow += lo * (x - slow)
            fast += hi * (x - fast)
            envelope = min(1, t / attack) * math.exp(-6.5 * max(0, t - attack) / duration)
            output[int(start * rate) + index] += gain * (fast - slow) * envelope
    peak = max(map(abs, output))
    pcm = b"".join(struct.pack("<h", int(32767 * volume * n / peak)) for n in output)
    subprocess.run(["ffmpeg", "-nostdin", "-hide_banner", "-loglevel", "error", "-y",
                    "-f", "s16le", "-ac", "1", "-ar", str(rate), "-i", "pipe:0",
                    "-map_metadata", "-1", "-c:a", "libmp3lame", "-b:a", "128k",
                    str(root / (name + ".mp3"))], input=pcm, check=True)


effect("星砂", [(0, .19, .003, 1000, 1), (.036, .13, .004, 3930, .55),
               (.089, .15, .002, 3110, .56), (.142, .24, .002, 5080, .28)])
effect("叩木", [(0, .14, .0015, 210, 1), (.001, .042, .001, 1320, .46),
               (.098, .145, .002, 205, .55), (.099, .047, .001, 1290, .26)], .69)
effect("微风", [(0, .50, .095, 375, .82), (.035, .37, .075, 990, .5),
               (.085, .39, .044, 2810, .15), (.128, .43, .015, 350, .35)], .43)
