#!/usr/bin/env python3
"""Idiomas de Entre Dos Mons (castellano, català, English).

Busca TODOS los textos que ve el jugador y comprueba que estén traducidos:
  · L.T("...") y L.F("...") del código (Assets/Scripts)
  · nombres de nivel, títulos e historias de los puzles y descripciones de los cables (LevelLibrary*.cs)
  · logros (Achievements.cs) y páginas del cuaderno (NotebookPage.cs)
  · diálogos y nombres de personaje (Resources/Dialogues/dialogos_es.json)
Las traducciones están en Tools/traducciones/ca.json y en.json ({"texto en castellano": "traducción"}).
Genera Assets/Resources/Lang/textos.json, que es lo que lee el juego (clase L, Core/Localization.cs).

Uso:  python3 Tools/idiomas.py            → genera textos.json y avisa de lo que falta
      python3 Tools/idiomas.py --faltan   → además escribe Tools/traducciones/faltan.json para rellenarlo
"""
import json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(ROOT, "Assets", "Scripts")
STR = r'"((?:[^"\\]|\\.)*)"'


def unescape(s):
    out, i = [], 0
    while i < len(s):
        c = s[i]
        if c == "\\" and i + 1 < len(s):
            n = s[i + 1]
            out.append({"n": "\n", "t": "\t", '"': '"', "\\": "\\", "'": "'"}.get(n, n))
            i += 2
        else:
            out.append(c)
            i += 1
    return "".join(out)


def has_letters(t):
    return re.search(r"[A-Za-zÁÉÍÓÚáéíóúñÑüÜ]", re.sub(r"<[^>]+>", "", t)) is not None


def collect():
    keys = {}   # texto → de dónde sale (para el informe)

    def add(t, where):
        if t and has_letters(t) and t not in keys:
            keys[t] = where

    for folder, _, files in os.walk(SCRIPTS):
        if os.sep + "Editor" in folder or os.sep + "Validation" in folder:
            continue
        for f in files:
            if not f.endswith(".cs"):
                continue
            path = os.path.join(folder, f)
            src = open(path, encoding="utf-8").read()
            rel = os.path.relpath(path, SCRIPTS)
            for m in re.finditer(r"\bL\.[TF]\(\s*" + STR, src):
                add(unescape(m.group(1)), rel)
            if f.startswith("LevelLibrary"):
                for m in re.finditer(r"new LevelDefinition\(\s*" + STR, src):
                    add(unescape(m.group(1)), rel + " (nivel)")
                for m in re.finditer(r"new PuzzleSpot\([^\"]*?" + STR + r"(?:\s*,\s*" + STR + r")?", src):
                    add(unescape(m.group(1)), rel + " (puzle)")
                    if m.group(2):
                        add(unescape(m.group(2)), rel + " (puzle)")
                for m in re.finditer(r"new ChannelInfo\('\w',\s*" + STR, src):
                    add(unescape(m.group(1)), rel + " (cable)")
            if f == "Achievements.cs":
                for m in re.finditer(r"new Achievement\(\s*" + STR + r"\s*,\s*" + STR + r"\s*,\s*" + STR, src):
                    add(unescape(m.group(2)), rel)
                    add(unescape(m.group(3)), rel)
            if f == "NotebookPage.cs":
                for m in re.finditer(r"\{\s*\d+\s*,\s*" + STR + r"\s*\}", src):
                    add(unescape(m.group(1)), rel)
                for m in re.finditer(r'\?\s*t\s*:\s*' + STR, src):
                    add(unescape(m.group(1)), rel)
            if f == "CustomLevels.cs":   # editor de niveles: nombres de herramientas y motivos de error
                for m in re.finditer(r"T\('.',\s*" + STR + r"\)", src):
                    add(unescape(m.group(1)), rel + " (herramienta)")
                for m in re.finditer(r"\b(?:reason|error)\s*=\s*" + STR, src):
                    add(unescape(m.group(1)), rel + " (aviso)")
            if f == "LevelEditor.cs":
                for m in re.finditer(r"\?\?\s*" + STR, src):
                    add(unescape(m.group(1)), rel)
            # Textos dentro de L.T(a ? "x" : "y"): también se traducen.
            for m in re.finditer(r"\bL\.T\([^;\n]*?\?\s*" + STR + r"\s*:\s*" + STR, src):
                add(unescape(m.group(1)), rel)
                add(unescape(m.group(2)), rel)
            for m in re.finditer(r":\s*" + STR + r"\s*\)\s*;", src):
                pass

    dlg = json.load(open(os.path.join(ROOT, "Assets", "Resources", "Dialogues", "dialogos_es.json"), encoding="utf-8"))
    for s in dlg["speakers"]:
        add(s["name"], "diálogos (nombre)")
    for d in dlg["dialogues"]:
        for line in d["lines"]:
            add(line["text"], "diálogo " + d["id"])
    return keys


def main():
    keys = collect()
    tdir = os.path.join(ROOT, "Tools", "traducciones")
    os.makedirs(tdir, exist_ok=True)
    tr = {}
    for lang in ("ca", "en"):
        p = os.path.join(tdir, lang + ".json")
        tr[lang] = json.load(open(p, encoding="utf-8")) if os.path.exists(p) else {}

    rows, missing = [], {"ca": {}, "en": {}}
    for es in keys:
        row = {"es": es, "ca": tr["ca"].get(es, ""), "en": tr["en"].get(es, "")}
        for lang in ("ca", "en"):
            if not row[lang]:
                missing[lang][es] = keys[es]
            else:
                # Las etiquetas <color>, <b> y los huecos {0} tienen que estar también en la traducción.
                for token in re.findall(r"\{\d\}", es):
                    if token not in row[lang]:
                        print(f"  ¡OJO! falta {token} en la traducción ({lang}) de: {es[:60]}")
                if es.count("<") != row[lang].count("<"):
                    print(f"  ¡OJO! etiquetas distintas ({lang}) en: {es[:60]}")
        rows.append(row)

    out = os.path.join(ROOT, "Assets", "Resources", "Lang")
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "textos.json"), "w", encoding="utf-8") as f:
        json.dump({"rows": rows}, f, ensure_ascii=False, indent=1)

    unused = {lang: [k for k in tr[lang] if k not in keys] for lang in tr}
    print(f"Textos: {len(keys)} · sin traducir al català: {len(missing['ca'])} · sin traducir al inglés: {len(missing['en'])}")
    for lang in unused:
        if unused[lang]:
            print(f"  ({len(unused[lang])} traducciones de {lang} ya no se usan)")
    if "--faltan" in sys.argv:
        json.dump(missing, open(os.path.join(tdir, "faltan.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print("Escrito Tools/traducciones/faltan.json")
    return 0 if not missing["ca"] and not missing["en"] else 1


if __name__ == "__main__":
    sys.exit(main())
