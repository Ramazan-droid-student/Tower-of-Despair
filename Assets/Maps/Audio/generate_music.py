"""Create three original, seamlessly repeating 16-bar chiptune-inspired WAV loops."""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 22050
OUT = Path(__file__).parent


def synth(name, bpm, melody, chords, seed):
    randomizer = random.Random(seed)
    beat = 60 / bpm
    duration = beat * 32
    samples = [0.0] * int(duration * RATE)

    def note(start, length, midi, volume, instrument):
        freq = 440 * 2 ** ((midi - 69) / 12)
        begin = int(start * RATE)
        end = min(len(samples), int((start + length) * RATE))
        for i in range(begin, end):
            t = (i - begin) / RATE
            phase = (t * freq) % 1
            fade = min(1, t * 80, (end-i) / (RATE * 0.035))
            decay = math.exp(-t * (2.4 if instrument == 'pluck' else 0.55))
            if instrument == 'pluck':
                tone = math.sin(2*math.pi*phase) + .28*math.sin(4*math.pi*phase)
            elif instrument == 'bass':
                tone = math.sin(2*math.pi*phase) + .16*math.sin(6*math.pi*phase)
            else:
                tone = .55 if phase < .5 else -.55
            samples[i] += volume * tone * fade * decay

    for bar in range(8):
        chord = chords[bar % len(chords)]
        for step in range(4):
            position = (bar*4 + step) * beat
            note(position, beat*.45, chord[0]-12, .19, 'bass')
            if step in (1, 3):
                note(position, beat*.15, chord[1]+12, .055, 'pluck')
            # Soft deterministic percussion, faded at the edges of each hit.
            for j in range(int(RATE*.08)):
                idx = int(position*RATE)+j
                if idx < len(samples):
                    samples[idx] += randomizer.uniform(-1, 1) * .025 * math.exp(-j/(RATE*.014))
        for tone in chord:
            note(bar*4*beat, beat*3.9, tone, .055, 'sine')
        for step in range(4):
            pitch = melody[(bar*4+step) % len(melody)]
            if pitch:
                note((bar*4+step)*beat, beat*.8, pitch, .13, 'pluck')

    # Wrap a short tail into the opening to avoid an audible seam on repeat.
    overlap = int(RATE * .07)
    for i in range(overlap):
        blend = i / overlap
        samples[i] = samples[i]*blend + samples[-overlap+i]*(1-blend)
    path = OUT / (name + '.wav')
    with wave.open(str(path), 'wb') as audio:
        audio.setnchannels(1)
        audio.setsampwidth(2)
        audio.setframerate(RATE)
        audio.writeframes(b''.join(struct.pack('<h', int(max(-1,min(1,s)) * 23000)) for s in samples))
    print(path.name)


if __name__ == '__main__':
    synth('LeafVillage', 120, [69,72,74,76,74,72,69,67, 69,72,76,79,76,74,72,69],
          [(57,60,64),(53,57,60),(55,59,62),(52,55,59)], 3)
    synth('PirateIsland', 136, [72,76,79,76,74,72,69,72, 74,77,81,77,76,74,72,69],
          [(48,52,55),(53,57,60),(55,59,62),(48,52,55)], 17)
    synth('SoulCity', 104, [69,72,76,72,67,69,72,0, 65,69,72,69,64,65,69,0],
          [(57,60,64),(53,57,60),(50,53,57),(52,55,59)], 29)
