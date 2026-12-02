"""Extiende los stingers seleccionados de Kenney (CC0) sin cambiar sus IDs.

python Tools/Audio/extend_stingers.py
python Tools/Audio/extend_stingers.py --check

Usa las dependencias del pipeline de audio: NumPy, SciPy y SoundFile.
"""

import argparse
from pathlib import Path
from tempfile import NamedTemporaryFile

import numpy as np
from scipy.signal import butter, find_peaks, sosfilt
import soundfile as sf

import gs_audio as audio


SOURCES = Path(__file__).resolve().parent / "StingerSources"
DESTINATION = Path(__file__).resolve().parents[2] / "Assets" / "_Project" / "Audio" / "Music"
LENGTHS = {"stinger_victory_02.ogg": 2.8, "stinger_fail_03.ogg": 2.6}
REFLECTIONS = (
    (0.037, 0.09), (0.061, 0.076), (0.089, 0.067), (0.113, 0.049),
    (0.151, 0.042), (0.207, 0.034), (0.271, 0.025), (0.353, 0.018),
    (0.443, 0.012), (0.552, 0.008),
)


def ending_tones(original):
    ending = original[-audio.n_of(0.24):-audio.n_of(0.035)]
    mono = ending.mean(axis=1)
    fft_size = 32768
    magnitudes = np.abs(np.fft.rfft(mono * np.hanning(len(mono)), n=fft_size))
    grid = np.fft.rfftfreq(fft_size, 1 / audio.SR)
    candidates, _ = find_peaks(magnitudes, distance=round(38 * fft_size / audio.SR))
    candidates = candidates[(grid[candidates] >= 110) & (grid[candidates] <= 2400)]
    if not candidates.size:
        raise ValueError("La nota final no tiene picos útiles para el sustain")
    picked = candidates[np.argsort(magnitudes[candidates])[-3:]]
    weights = magnitudes[picked]
    return grid[picked], weights / weights.sum()


def extend(original, seconds):
    frame_count = audio.n_of(seconds)
    if original.shape[1] != 2 or original.shape[0] >= frame_count:
        raise ValueError("Se espera el stinger estéreo original y una duración mayor")

    dry = np.zeros((frame_count, 2))
    dry[:len(original)] = original
    join = len(original) - audio.n_of(0.16)
    t = audio.t_axis(frame_count - join)
    frequencies, weights = ending_tones(original)
    sustain = np.sin(2 * np.pi * t[:, None] * frequencies) @ weights
    attack = np.sin(0.5 * np.pi * np.minimum(t / 0.12, 1)) ** 2
    decay = np.exp(-2.65 * t / t[-1])
    dry[join:] += (0.19 * np.max(np.abs(original)) * sustain * attack * decay)[:, None]

    # Reflexiones estéreo oscuras, más separadas y débiles al final.
    damped = sosfilt(butter(2, 3600, fs=audio.SR, output="sos"), dry, axis=0)
    mixed = dry.copy()
    for index, (delay, gain) in enumerate(REFLECTIONS):
        samples = audio.n_of(delay)
        reflection = damped[:-samples, ::-1] if index % 2 else damped[:-samples]
        mixed[samples:] += gain * reflection

    release = audio.n_of(0.34)
    mixed[-release:] *= (np.cos(np.linspace(0, np.pi / 2, release)) ** 2)[:, None]
    fade_in = audio.n_of(0.005)
    mixed[:fade_in] *= np.linspace(0, 1, fade_in)[:, None]
    return audio.normalize(mixed)


def validate(path, seconds):
    samples, rate = sf.read(path, always_2d=True, dtype="float32")
    if rate != audio.SR or samples.shape != (audio.n_of(seconds), 2):
        raise ValueError(f"Duración o formato incorrecto en {path.name}")
    peak = float(np.max(np.abs(samples)))
    if not 0 < peak < 0.999:
        raise ValueError(f"Pico inválido o saturado en {path.name}: {peak}")

    hop = audio.n_of(0.025)
    blocks = samples[:len(samples) // hop * hop].reshape(-1, hop, 2)
    rms = np.sqrt(np.mean(blocks ** 2, axis=(1, 2)))
    audible = np.flatnonzero(rms >= 10 ** (-45 / 20))
    end = (audible[-1] + 1) * hop / rate if audible.size else 0
    if end < 2:
        raise ValueError(f"La cola audible de {path.name} acaba antes de 2 s")
    return samples, 20 * np.log10(peak), end


def save(path, original, seconds):
    with NamedTemporaryFile(dir=SOURCES, suffix=".tmp", delete=False) as handle:
        temporary = Path(handle.name)
    try:
        sf.write(temporary, extend(original, seconds), audio.SR, format="OGG", subtype="VORBIS")
        new, _, _ = validate(temporary, seconds)
        if path.exists():
            current, rate = sf.read(path, always_2d=True, dtype="float32")
            if rate == audio.SR and np.array_equal(current, new):
                return
        temporary.replace(path)
    finally:
        temporary.unlink(missing_ok=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Solo comprueba los archivos de Unity")
    args = parser.parse_args()
    for name, seconds in LENGTHS.items():
        path = DESTINATION / name
        original = audio.load(SOURCES / name, mono=False)
        if not args.check:
            save(path, original, seconds)
        _, peak_db, end = validate(path, seconds)
        print(f"{name}: {len(original) / audio.SR:.3f} -> {seconds:.3f} s, pico {peak_db:.2f} dBFS, cola audible {end:.2f} s")


if __name__ == "__main__":
    main()
