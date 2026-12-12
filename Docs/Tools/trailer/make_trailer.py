#!/usr/bin/env python3
"""
Monta el tráiler de NitroRhythm a partir de los fotogramas grabados por la prueba
TrailerRecorder (NITRO_TRAILER_DIR) y de la música del juego exportada a WAV.

  python3 make_trailer.py <carpeta_footage> <salida.mp4>

Los cortes caen en el compás de la pista elegida (Echoris, 128 BPM): cada plano dura un número
entero de compases. Los títulos usan la tipografía Orbitron del juego.
"""
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

FOOT = Path(sys.argv[1])
OUT = Path(sys.argv[2])
ROOT = Path(__file__).resolve().parents[3]
FONT_TITLE = ROOT / "Assets" / "Fonts" / "Orbitron.ttf"
FONT_TEXT = ROOT / "Assets" / "Fonts" / "Rajdhani-Bold.ttf"
FPS = 30
BPM = 128.0
BAR = 4 * 60.0 / BPM          # 1.875 s
MUSIC = FOOT / "audio" / "echoris.wav"

# (segmento, inicio en segundos dentro del segmento, duración en compases, título opcional)
EDIT = [
    ("01_splash", 2.0, 1, None),
    ("CARD", 0, 1, "UNA CARRERA DONDE|LA MÚSICA CONSTRUYE LA PISTA"),
    ("02_menu", 0.6, 1, None),
    ("05_historia", 3.0, 1, None),
    ("05_historia", 9.0, 2, None),
    ("05_historia", 14.8, 1, None),
    ("03_seleccion", 0.2, 1, "ELIGE A TU PILOTO"),
    ("04_cancion", 0.5, 1, "SUBE TU PROPIA CANCIÓN"),
    ("06_tarjeta_cuenta", 1.7, 2, None),
    ("07_carrera_percusalia", 0.6, 3, "SALTA AL RITMO|CADA HUECO CAE EN UN BEAT"),
    ("09_0_echoris_chase", 0.0, 1, "7 DOMINIOS MUSICALES"),
    ("09_1_treble_spire_chase", 1.4, 1, None),
    ("09_2_noctua_chord_chase", 0.0, 1, None),
    ("09_3_bassline_abyss_chase", 1.0, 1, None),
    ("09_4_void_crescendo_chase", 1.6, 1, "ESCAPA DE VOX NULL"),
    ("11_final", 2.6, 1, None),
    ("11_final", 13.2, 1, None),
    ("12_resultados", 1.2, 1, None),
]
END_BARS = 3


def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode != 0:
        print(" ".join(map(str, cmd)))
        print(r.stderr[-2000:])
        raise SystemExit(1)


def title_filter(text, tmp, index, duration):
    """Title in two lines (main | subtitle) that slides in and fades out."""
    main, _, sub = text.partition("|")
    files = []
    for k, t in enumerate((main, sub)):
        if not t:
            continue
        f = Path(tmp) / f"title_{index}_{k}.txt"
        f.write_text(t, encoding="utf-8")
        files.append((k, f))
    fade = f"if(lt(t,0.25),t/0.25,if(gt(t,{duration - 0.3:.3f}),max(0,({duration:.3f}-t)/0.3),1))"
    parts = ["drawbox=x=0:y=ih-300:w=iw:h=300:color=0x05030f@0.72:t=fill"]
    for k, f in files:
        if k == 0:
            parts.append(f"drawtext=fontfile='{FONT_TITLE}':textfile='{f}':fontsize=78:fontcolor=white:"
                         f"borderw=3:bordercolor=0x33ccff@0.7:x=(w-text_w)/2:y=h-250:alpha='{fade}'")
        else:
            parts.append(f"drawtext=fontfile='{FONT_TEXT}':textfile='{f}':fontsize=48:fontcolor=0xff4dbf:"
                         f"x=(w-text_w)/2:y=h-140:alpha='{fade}'")
    return ",".join(parts)


def card(text, bars, tmp, index):
    """Full-screen title card between shots (dark background, two lines)."""
    duration = bars * BAR
    main, _, sub = text.partition("|")
    parts = []
    for k, (t, font, size, color, y) in enumerate(((main, FONT_TITLE, 84, "white", "h/2-90"),
                                                   (sub, FONT_TITLE, 64, "0xff4dbf", "h/2+20"))):
        f = Path(tmp) / f"card_{index}_{k}.txt"
        f.write_text(t, encoding="utf-8")
        delay = 0.12 * k
        alpha = f"if(lt(t,{delay}),0,if(lt(t,{delay + 0.25}),(t-{delay})/0.25,if(gt(t,{duration - 0.25:.3f}),max(0,({duration:.3f}-t)/0.25),1)))"
        parts.append(f"drawtext=fontfile='{font}':textfile='{f}':fontsize={size}:fontcolor={color}:"
                     f"borderw=2:bordercolor=0x33ccff@0.5:x=(w-text_w)/2:y={y}:alpha='{alpha}'")
    out = Path(tmp) / f"clip_{index:02d}.mp4"
    run(["ffmpeg", "-y", "-loglevel", "error", "-f", "lavfi", "-i", f"color=c=0x05030f:s=1920x1080:d={duration:.3f}:r={FPS}",
         "-vf", ",".join(parts) + ",format=yuv420p", "-c:v", "libx264", "-crf", "18", str(out)])
    return out


def clip(segment, start, bars, title, tmp, index):
    if segment == "CARD":
        return card(title, bars, tmp, index)
    src = FOOT / segment
    frames = sorted(src.glob("f*.jpg"))
    if not frames:
        print("falta", segment)
        return None
    first = min(int(round(start * FPS)), max(0, len(frames) - 1))
    count = int(round(bars * BAR * FPS))
    out = Path(tmp) / f"clip_{index:02d}.mp4"
    vf = "scale=1920:1080,setsar=1"
    if title:
        vf += "," + title_filter(title, tmp, index, bars * BAR)
    vf += ",format=yuv420p"
    # Pad with the last frame if the segment is shorter than the cut.
    vf += f",tpad=stop_mode=clone:stop_duration={bars * BAR:.3f}"
    run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-start_number", str(first),
         "-i", str(src / "f%05d.jpg"), "-frames:v", str(count), "-vf", vf,
         "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-r", str(FPS), str(out)])
    return out


def end_card(tmp):
    duration = END_BARS * BAR
    lines = [
        ("NITRO", FONT_TITLE, 190, "0x33ccff", "h/2-300", 0.0),
        ("RHYTHM", FONT_TITLE, 190, "0xff4dbf", "h/2-110", 0.15),
        ("CARRERAS AL RITMO DE TU MÚSICA", FONT_TEXT, 54, "white", "h/2+110", 0.6),
        ("WINDOWS  ·  LINUX  ·  MACOS  ·  WEB", FONT_TEXT, 44, "0xffc726", "h/2+200", 0.9),
        ("Jenifer Daniela Urbano Córdoba  ·  SENA  ·  Desarrollo de Videojuegos y Entornos Interactivos", FONT_TEXT, 32, "0xb0b8d0", "h-110", 1.2),
    ]
    parts = []
    for i, (text, font, size, color, y, delay) in enumerate(lines):
        f = Path(tmp) / f"end_{i}.txt"
        f.write_text(text, encoding="utf-8")
        alpha = f"if(lt(t,{delay}),0,if(lt(t,{delay + 0.35}),(t-{delay})/0.35,if(gt(t,{duration - 0.5:.3f}),max(0,({duration:.3f}-t)/0.5),1)))"
        parts.append(f"drawtext=fontfile='{font}':textfile='{f}':fontsize={size}:fontcolor={color}:"
                     f"x=(w-text_w)/2:y={y}:alpha='{alpha}'")
    out = Path(tmp) / "clip_end.mp4"
    run(["ffmpeg", "-y", "-loglevel", "error", "-f", "lavfi", "-i", f"color=c=0x05030f:s=1920x1080:d={duration:.3f}:r={FPS}",
         "-vf", ",".join(parts) + ",format=yuv420p", "-c:v", "libx264", "-crf", "18", str(out)])
    return out


def main():
    tmp = tempfile.mkdtemp(prefix="trailer_")
    try:
        clips = [c for i, (seg, start, bars, title) in enumerate(EDIT) if (c := clip(seg, start, bars, title, tmp, i))]
        clips.append(end_card(tmp))
        listing = Path(tmp) / "list.txt"
        listing.write_text("".join(f"file '{c}'\n" for c in clips))
        video = Path(tmp) / "video.mp4"
        run(["ffmpeg", "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", str(listing), "-c", "copy", str(video)])

        total = sum(b for _, _, b, _ in EDIT) * BAR + END_BARS * BAR
        # Music: the Echoris loop (128 BPM) repeated to the full length, fade in/out; a goal hit on the end card.
        end_start = total - END_BARS * BAR
        goal = FOOT / "audio" / "sfx_goal.wav"
        boost = FOOT / "audio" / "sfx_boost.wav"
        audio = Path(tmp) / "audio.wav"
        filt = (f"[0:a]aloop=loop=-1:size=2e9,atrim=0:{total:.3f},afade=t=in:d=0.8,afade=t=out:st={total - 1.5:.3f}:d=1.5,volume=0.9[m];"
                f"[1:a]adelay={int(end_start * 1000)}|{int(end_start * 1000)},volume=0.8[g];"
                f"[2:a]adelay={int(2 * BAR * 1000)}|{int(2 * BAR * 1000)},volume=0.6[b];"
                f"[m][g][b]amix=inputs=3:duration=first:normalize=0,alimiter=limit=0.95[out]")
        run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(MUSIC), "-i", str(goal), "-i", str(boost),
             "-filter_complex", filt, "-map", "[out]", "-ac", "2", "-ar", "44100", str(audio)])

        OUT.parent.mkdir(parents=True, exist_ok=True)
        run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(video), "-i", str(audio),
             "-vf", f"fade=t=in:d=0.5,fade=t=out:st={total - 0.8:.3f}:d=0.8",
             "-c:v", "libx264", "-preset", "slow", "-crf", "19", "-pix_fmt", "yuv420p",
             "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", str(OUT)])
        print(f"OK {OUT} ({total:.1f} s)")
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


if __name__ == "__main__":
    main()
