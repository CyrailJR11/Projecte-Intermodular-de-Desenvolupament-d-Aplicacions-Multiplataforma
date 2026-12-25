# -*- coding: utf-8 -*-
"""
Generador de los niveles nuevos de la versión final de Entre Dos Mons.

Cada nivel se describe con órdenes sencillas (poner texto, poner una compuerta, poner cables...) y este
script escribe Assets/Scripts/Levels/LevelLibraryFinal.cs con los mapas de texto que lee el LevelBuilder.
Los niveles se siguen generando por código en Unity: esto solo escribe los mapas.

Uso:  python3 Tools/niveles_finales.py
Después: en Unity, menú Entre Dos Mons > 5. Validar niveles (o los tests EditMode).

Plantilla de cada nivel (22 filas):
  filas 0-8   cielo y bosque (Nil camina por la fila 8)
  fila 9      hierba '='       filas 10-11 tierra '#'
  fila 12     techo de la cueva 'R'
  filas 13-19 cueva (Volt camina por la fila 19)
  fila 20     suelo de la cueva 'r'    fila 21 roca 'R'
"""
import os

GROUND, CAVE_FLOOR = 8, 19


class Level:
    def __init__(self, name, width, zone):
        self.name, self.w, self.zone = name, width, zone
        self.g = []
        for row in range(22):
            fill = '.'
            if row == 9: fill = '='
            elif row in (10, 11): fill = '#'
            elif row == 12: fill = 'R'
            elif row == 20: fill = 'r'
            elif row == 21: fill = 'R'
            self.g.append([fill] * width)
        self.wires = [['.'] * width for _ in range(22)]
        self.channels, self.dialogues, self.puzzles = [], [], []

    # ---- dibujo ----
    def put(self, x, row, text):
        for i, ch in enumerate(text):
            if ch != ' ':
                self.g[row][x + i] = ch
        return self

    def vput(self, x, row, text):
        for i, ch in enumerate(text):
            if ch != ' ':
                self.g[row + i][x] = ch
        return self

    def rect(self, x0, x1, r0, r1, ch):
        for r in range(r0, r1 + 1):
            for x in range(x0, x1 + 1):
                self.g[r][x] = ch
        return self

    def wire(self, x, row, letter, length=1, vertical=False):
        for i in range(length):
            if vertical: self.wires[row + i][x] = letter
            else: self.wires[row][x + i] = letter
        return self

    def obj(self, x, row, ch, letter=None):
        self.g[row][x] = ch
        if letter: self.wire(x, row, letter)
        return self

    def door(self, x, top, bottom, letter):
        for r in range(top, bottom + 1):
            self.g[r][x] = 'D'
        return self.wire(x, top, letter, bottom - top + 1, True)

    def hatch(self, x0, x1, row, letter):
        for x in range(x0, x1 + 1):
            self.g[row][x] = 'D'
        return self.wire(x0, row, letter, x1 - x0 + 1)

    def lift(self, x0, x1, bottom, top, letter):
        for x in range(x0, x1 + 1):
            self.g[bottom][x] = 'H'
            for r in range(top, bottom):
                self.g[r][x] = ':'
        self.wire(x0, bottom, letter, x1 - x0 + 1)
        return self

    def hole(self, x0, x1):
        """Hueco en la hierba del bosque (se cae al vacío... o a una galería)."""
        for x in range(x0, x1 + 1):
            self.g[9][x] = '.'
        return self

    # ---- datos ----
    def channel(self, letter, text, require_all=False):
        self.channels.append((letter, text, require_all)); return self

    def dialogue(self, x, row, digit, dlg_id, who, interact=False):
        self.g[row][x] = digit
        self.dialogues.append((digit, dlg_id, who, interact)); return self

    def puzzle(self, letter, kind, title, story):
        self.puzzles.append((letter, kind, title, story)); return self

    # ---- salida C# ----
    def to_cs(self):
        q = lambda s: '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'
        out = []
        out.append('            new LevelDefinition(' + q(self.name) + ',')
        out.append('            new[]')
        out.append('            {')
        for row in self.g: out.append('                ' + q(''.join(row)) + ',')
        out.append('            },')
        out.append('            new[]   // capa de cables')
        out.append('            {')
        for row in self.wires: out.append('                ' + q(''.join(row)) + ',')
        out.append('            },')
        out.append('            new[]')
        out.append('            {')
        out[-2] = '            new ChannelInfo[]'
        for letter, text, req in self.channels:
            out.append("                new ChannelInfo('%s', %s%s)," % (letter, q(text), ', requireAll: true' if req else ''))
        out.append('            },')
        out.append('            new[]')
        out.append('            {')
        out[-2] = '            new DialogueSpot[]'
        for digit, dlg, who, interact in self.dialogues:
            act = ', DialogueTrigger.Activation.AlInteractuar' if interact else ''
            out.append("                new DialogueSpot('%s', %s, DialogueTrigger.Who.%s%s)," % (digit, q(dlg), who, act))
        out.append('            },')
        out.append('            new[]')
        out.append('            {')
        out[-2] = '            new PuzzleSpot[]'
        for letter, kind, title, story in self.puzzles:
            out.append("                new PuzzleSpot('%s', PuzzleKind.%s, %s, %s)," % (letter, kind, q(title), q(story)))
        out.append('            },')
        limit = getattr(self, 'time_limit', 0)
        out.append('            ' + q(self.zone) + (', timeLimit: %df' % limit if limit else '') + '),')
        return '\n'.join(out)


LEVELS = []


def level(name, width, zone):
    lv = Level(name, width, zone)
    LEVELS.append(lv)
    return lv


# =====================================================================================================
# Nivel 2 · El invernadero. Primer puzle con ventana (candado), primera pista en el otro mundo,
# primera llave y primer tubo neumático.
# =====================================================================================================
L = level("Capítulo 1 · El invernadero de la estación", 48, "Bosc de les Arrels")
# Bosque (Nil)
L.obj(1, GROUND, 'N').dialogue(3, GROUND, '1', "c1_04_rio_devuelto", "Nil")
L.obj(6, GROUND, 'Q', 'a')                 # nota de papá clavada en un poste: el código del candado
L.obj(10, GROUND, 'K')                     # llave del cobertizo de Avi Roc
L.obj(13, GROUND, 'Y', 'b')                # cerradura de la reja del desagüe (abre la compuerta de Volt)
L.door(18, 5, 8, 'a')                      # verja del invernadero (la abre el candado de Volt)
L.obj(22, GROUND, 'J', 'x')                # tubo neumático (lado del bosque)
L.obj(26, GROUND, 'U', 'c')                # cuadro eléctrico del invernadero (fusible → compuerta de Volt)
L.put(33, GROUND, 'BB').obj(34, GROUND - 1, 'n')
L.dialogue(40, GROUND, '3', "c1_08_semilla", "Nil")
L.obj(45, GROUND, 'E').put(29, GROUND, 'f').put(43, GROUND, 'a')
# Cueva (Volt)
L.obj(1, CAVE_FLOOR, 'V').obj(3, CAVE_FLOOR, 'c').dialogue(5, CAVE_FLOOR, '2', "c1_06_generador", "Volt")
L.obj(8, CAVE_FLOOR, 'Z', 'a')             # consola del candado de la verja
L.door(14, 13, 19, 'b')                    # compuerta del desagüe (la abre la cerradura de Nil)
L.obj(18, CAVE_FLOOR, 'F')                 # fusible de repuesto
L.obj(22, CAVE_FLOOR, 'J', 'x')            # tubo neumático (lado de la cueva)
L.put(26, CAVE_FLOOR, '^^^')
L.door(40, 13, 19, 'c')                    # compuerta del invernadero (sin corriente no se abre)
L.obj(45, CAVE_FLOOR, 'E')
L.put(2, 13, 'v').put(20, 13, 'v').put(30, 13, 'v').put(10, CAVE_FLOOR, 'b').put(31, CAVE_FLOOR, 'b')
L.put(42, 16, 'ggg').put(5, 15, 'hhh')
L.channel('a', "Candado de la consola (Volt, con el código de la nota de Nil) → abre la verja del invernadero")
L.channel('b', "Cerradura de la reja (Nil, con la llave) → abre la compuerta del desagüe de Volt")
L.channel('c', "Cuadro eléctrico (Nil, con el fusible que manda Volt) → da corriente a la compuerta del invernadero de Volt")
L.puzzle('a', "Candado", "Candado de la verja del invernadero",
         "Papá apuntó el código en una nota: «para que el viejo Roc no se olvide».")


# =====================================================================================================
# Nivel 3 · La cresta del viento. Péndulo sobre pinchos, cristal con la linterna, primera consola de
# tuberías (sin pista: se resuelve pensando) y una caja para escalar un muro.
# =====================================================================================================
L = level("Capítulo 2 · La cresta del viento", 52, "Carena del Vent / Mines de Cristall")
L.obj(1, GROUND, 'N').dialogue(3, GROUND, '1', "c2_01_carena", "Nil")
L.dialogue(6, GROUND, '4', "c2_04_pendulos", "Nil")
L.put(8, 9, '^^^^^^^^').obj(11, 3, 'P')          # barranco con pinchos: solo se cruza con el péndulo
L.dialogue(18, GROUND, '5', "c2_05_cresta_superada", "Nil")
L.door(22, 5, 8, 'a')                             # portón de la mina (lo abre el cristal que carga Volt)
L.obj(25, GROUND, 'p', 'b')                       # válvula de la galería (abre el paso de Volt)
L.door(30, 5, 8, 'c')                             # reja del mirador (la abre la consola de tuberías)
L.obj(33, GROUND, 'X')                            # caja para subir el muro
L.vput(37, 6, 'BBB').obj(37, 5, 'n')              # muro de 3 bloques (con una página encima)
L.obj(41, GROUND, 'p', 'd')                       # palanca del montacargas viejo (abre la última compuerta de Volt)
L.dialogue(44, GROUND, '6', "c2_06_donde_se_volvio", "Nil", interact=True)
L.obj(48, GROUND, 'E').put(27, GROUND, 'a').put(46, GROUND, 'f')
L.obj(1, CAVE_FLOOR, 'V').dialogue(3, CAVE_FLOOR, '2', "c2_02_minas", "Volt")
L.obj(8, 18, 'k', 'a')                            # cristal (se carga con la linterna)
L.dialogue(10, CAVE_FLOOR, '3', "c2_03_primer_cristal", "Volt")
L.door(13, 13, 19, 'b')
L.obj(16, CAVE_FLOOR, 'c')
L.obj(20, CAVE_FLOOR, 'Z', 'c')                   # consola de las tuberías de ventilación
L.dialogue(22, CAVE_FLOOR, '7', "c2_07_ventilacion", "Volt")
L.put(25, CAVE_FLOOR, '^^^')
L.door(34, 13, 19, 'd')
L.obj(48, CAVE_FLOOR, 'E')
L.put(4, 13, 'v').put(18, 13, 'v').put(28, 13, 'v').put(40, 13, 'v').put(30, CAVE_FLOOR, 'b').put(43, CAVE_FLOOR, 'b')
L.put(36, 15, 'ggg').put(5, 16, 'hhh')
L.channel('a', "Cristal de la mina (Volt lo carga con la linterna) → abre el portón de Nil")
L.channel('b', "Válvula de la galería (Nil) → abre la compuerta de Volt")
L.channel('c', "Consola de tuberías (Volt) → abre la reja del mirador de Nil")
L.channel('d', "Palanca del montacargas viejo (Nil) → abre la última compuerta de Volt")
L.puzzle('c', "Tuberias", "Tuberías de ventilación de las minas",
         "Gira las piezas para que el aire llegue de la entrada a la salida.")


# =====================================================================================================
# Nivel 4 · Mines de Cristall. Paneles de luces, intercambio de objetos en los dos sentidos
# (la llave baja a la mina, el fusible sube al bosque) y un río que Nil cruza a nado.
# =====================================================================================================
L = level("Capítulo 2 · Mines de Cristall", 50, "Mines de Cristall")
L.obj(1, GROUND, 'N').obj(5, GROUND, 'K')             # llave del minero, olvidada junto al camino
L.obj(8, GROUND, 'J', 'x')                             # tubo neumático 1 (bosque ↔ mina)
L.door(12, 5, 8, 'a')                                  # puerta de la caseta (la abren las luces de Volt)
L.obj(16, GROUND, 'p', 'b')                            # palanca de la vagoneta
L.put(19, 9, '~~~~~~').put(19, 10, 'wwwwww')           # poza: Nil la cruza nadando
L.door(28, 5, 8, 'c')                                  # verja (la abre la cerradura de la mina)
L.obj(31, GROUND, 'J', 'y')                            # tubo neumático 2
L.obj(33, GROUND, 'U', 'd')                            # cuadro eléctrico del ascensor de la mina
L.put(38, GROUND, 'BB').obj(39, GROUND - 1, 'n')
L.obj(46, GROUND, 'E').put(3, GROUND, 'f').put(25, GROUND, 'a').put(43, GROUND, 'L')
L.obj(1, CAVE_FLOOR, 'V').obj(5, CAVE_FLOOR, 'Z', 'a')  # consola de luces
L.obj(8, CAVE_FLOOR, 'J', 'x')
L.door(12, 13, 19, 'b')
L.obj(15, CAVE_FLOOR, 'F')                             # fusible en una caja de herramientas
L.obj(18, CAVE_FLOOR, 'Y', 'c')                        # cerradura de la verja (con la llave de Nil)
L.put(22, CAVE_FLOOR, '^^^').obj(27, CAVE_FLOOR, 'c')
L.obj(31, CAVE_FLOOR, 'J', 'y')
L.door(38, 13, 19, 'd')
L.obj(46, CAVE_FLOOR, 'E')
L.put(3, 13, 'v').put(16, 13, 'v').put(26, 13, 'v').put(42, 13, 'v').put(10, CAVE_FLOOR, 'b').put(35, CAVE_FLOOR, 'b')
L.put(40, 15, 'ggg').put(20, 16, 'hhh')
L.channel('a', "Paneles de luces (Volt) → abren la puerta de la caseta de Nil")
L.channel('b', "Palanca de la vagoneta (Nil) → abre la compuerta de Volt")
L.channel('c', "Cerradura de la mina (Volt, con la llave que baja Nil) → abre la verja de Nil")
L.channel('d', "Cuadro eléctrico (Nil, con el fusible que sube Volt) → abre la compuerta final de Volt")
L.puzzle('a', "Luces", "Paneles de luz de la galería",
         "Cada panel cambia también los de al lado. Enciéndelos todos.")

# =====================================================================================================
# Nivel 5 · Donde se volvió. Pistas cruzadas: la frecuencia de la radio está en el bosque y el plano de los
# engranajes está en la cueva. Nil sube a la meseta en el montacargas.
# =====================================================================================================
L = level("Capítulo 2 · Donde se volvió", 52, "Carena del Vent")
L.obj(1, GROUND, 'N').obj(5, GROUND, 'Q', 'b')        # frecuencia grabada en una roca
L.door(10, 5, 8, 'b')                                  # puente levadizo (lo baja la radio de Volt)
L.obj(14, GROUND, 'Z', 'c')                            # mecanismo de engranajes del puente
L.put(18, GROUND, 'f').put(21, GROUND, 'a')
L.lift(26, 27, GROUND, 4, 'd')                         # montacargas a la meseta
L.rect(28, 51, 4, 4, '=').rect(28, 51, 5, 8, '#')
L.obj(36, 3, 'p', 'e')                                 # palanca de la meseta
L.put(40, 3, 'BB').obj(41, 2, 'n')
L.obj(48, 3, 'E')
L.obj(1, CAVE_FLOOR, 'V').obj(5, CAVE_FLOOR, 'Z', 'b')  # radio de la estación
L.obj(7, CAVE_FLOOR, 'Q', 'c')                         # plano de engranajes en una pantalla
L.door(10, 13, 19, 'c')
L.obj(16, CAVE_FLOOR, 'G', 'd').dialogue(18, CAVE_FLOOR, '8', "c2_08_iluminacion_brote", "Volt")
L.put(20, CAVE_FLOOR, '^^^').obj(22, 13, 'v')
L.door(26, 13, 19, 'e')
L.dialogue(40, CAVE_FLOOR, '9', "c2_09_puertas_ascensor", "Volt")
L.obj(48, CAVE_FLOOR, 'E').obj(33, CAVE_FLOOR, 'c')
L.put(3, 13, 'v').put(30, 13, 'v').put(44, 13, 'v').put(12, CAVE_FLOOR, 'b').put(37, CAVE_FLOOR, 'b').put(34, 15, 'ggg')
L.channel('b', "Radio (Volt, con la frecuencia que lee Nil) → baja el puente de Nil")
L.channel('c', "Engranajes (Nil, con el plano que ve Volt) → abren la compuerta de Volt")
L.channel('d', "Terminal de Volt → da corriente al montacargas de Nil")
L.channel('e', "Palanca de la meseta (Nil) → abre la compuerta final de Volt")
L.puzzle('b', "Radio", "Radio de la estación",
         "Gira los diales hasta la frecuencia que Nil encuentre grabada en la roca.")
L.puzzle('c', "Engranajes", "Mecanismo del puente",
         "Coloca los engranajes para que la manivela mueva la rueda del puente.")

# =====================================================================================================
# Nivel 6 · Cim Glaçat. Volt cruza un suelo de pinchos andando por el techo. Juego de memoria.
# =====================================================================================================
L = level("Capítulo 3 · Cim Glaçat", 50, "Cim Glaçat / Nucli")
L.obj(1, GROUND, 'N').dialogue(3, GROUND, '1', "c3_01_cim_glacat", "Nil")
L.obj(8, GROUND, 'Z', 'a')                             # panel de memoria de la estación meteorológica
L.put(11, GROUND, 'a').put(17, GROUND, 'f')
L.door(26, 5, 8, 'b')
L.obj(30, GROUND, 'Q', 'c')                            # código del candado escrito en la escarcha
L.put(33, GROUND, 'BB').obj(34, GROUND - 1, 'n')
L.door(37, 5, 8, 'c')
L.obj(41, GROUND, 'p', 'd')
L.obj(46, GROUND, 'E').put(44, GROUND, 'L')
L.obj(1, CAVE_FLOOR, 'V')
L.door(10, 13, 19, 'a')
L.dialogue(12, CAVE_FLOOR, '2', "c3_02_techo", "Volt")
L.put(14, CAVE_FLOOR, '^^^^^^^^')                      # suelo de pinchos: solo se cruza por el techo
L.obj(24, CAVE_FLOOR, 'G', 'b')
L.obj(28, CAVE_FLOOR, 'Z', 'c').obj(30, CAVE_FLOOR, 'c')
L.door(34, 13, 19, 'd')
L.obj(46, CAVE_FLOOR, 'E')
L.put(4, 13, 'v').put(36, 13, 'v').put(42, 13, 'v').put(6, CAVE_FLOOR, 'b').put(40, CAVE_FLOOR, 'b').put(38, 15, 'ggg')
L.channel('a', "Panel de memoria (Nil) → abre la compuerta de Volt")
L.channel('b', "Terminal de Volt → abre la puerta de la estación meteorológica de Nil")
L.channel('c', "Candado de Volt (con el código que lee Nil en la escarcha) → abre la verja de Nil")
L.channel('d', "Palanca de Nil → abre la compuerta final de Volt")
L.puzzle('a', "Memoria", "Panel de memoria de la estación",
         "Las luces se encienden en orden. Repite la secuencia.")
L.puzzle('c', "Candado", "Candado del almacén del Nucli",
         "El código está escrito en la escarcha de la ventana, en el mundo de Nil.")

# =====================================================================================================
# Nivel 7 · Batería crítica. Puzle deslizante, doble intercambio por tubos (fusible para Volt, llave para Nil).
# =====================================================================================================
L = level("Capítulo 3 · Batería crítica", 50, "Nucli")
L.obj(1, GROUND, 'N').obj(5, GROUND, 'F')              # fusible en el refugio de montaña
L.obj(8, GROUND, 'J', 'x')
L.door(12, 5, 8, 'a')
L.obj(16, GROUND, 'J', 'y')
L.obj(20, GROUND, 'Y', 'c')                            # cerradura del cobertizo (abre la compuerta de Volt)
L.door(24, 5, 8, 'b')
L.put(27, GROUND, 'BB').obj(28, GROUND - 1, 'n')
L.obj(32, GROUND, 'p', 'd')
L.obj(46, GROUND, 'E').put(38, GROUND, 'a').put(42, GROUND, 'f')
L.obj(1, CAVE_FLOOR, 'V').dialogue(3, CAVE_FLOOR, '3', "c3_03_bateria_critica", "Volt")
L.obj(6, CAVE_FLOOR, 'Z', 'a')                         # puzle deslizante de la cerradura magnética
L.obj(8, CAVE_FLOOR, 'J', 'x')
L.obj(10, CAVE_FLOOR, 'U', 'b')                        # cuadro eléctrico (con el fusible de Nil)
L.obj(13, CAVE_FLOOR, 'K')                             # llave del cobertizo, caída en la cueva
L.obj(16, CAVE_FLOOR, 'J', 'y')
L.door(18, 13, 19, 'c')
L.put(22, CAVE_FLOOR, '^^^').put(28, CAVE_FLOOR, '^^^')
L.door(36, 13, 19, 'd')
L.obj(40, CAVE_FLOOR, 'c').dialogue(41, CAVE_FLOOR, '4', "c3_04_cargador_salvado", "Volt", interact=True)
L.obj(46, CAVE_FLOOR, 'E')
L.put(5, 13, 'v').put(25, 13, 'v').put(33, 13, 'v').put(44, 13, 'v').put(30, 15, 'ggg')
L.channel('a', "Puzle deslizante (Volt) → abre la puerta de Nil")
L.channel('b', "Cuadro eléctrico (Volt, con el fusible que manda Nil) → abre el portón de Nil")
L.channel('c', "Cerradura del cobertizo (Nil, con la llave que manda Volt) → abre la compuerta de Volt")
L.channel('d', "Palanca de Nil → abre la compuerta del cargador de Volt")
L.puzzle('a', "Deslizante", "Cerradura magnética",
         "Desliza las piezas hasta ordenar la imagen de la estación.")

# =====================================================================================================
# Nivel 8 · El Nucli. Engranajes con plano en la cueva y una compuerta doble que necesita a los dos a la vez.
# =====================================================================================================
L = level("Capítulo 3 · El Nucli", 52, "Nucli")
L.obj(1, GROUND, 'N').obj(8, GROUND, 'Z', 'a')         # engranajes de la esclusa
L.door(14, 5, 8, 'b')
L.obj(18, GROUND, 'p', 'c')                            # palanca de seguridad (1 de 2)
L.door(24, 5, 8, 'c')
L.put(28, 9, '~~~~~').put(28, 10, 'wwwww')
L.put(35, GROUND, 'BB').obj(36, GROUND - 1, 'n')
L.obj(40, GROUND, 'p', 'd')
L.dialogue(44, GROUND, '5', "c3_05_ascensor", "Cualquiera")
L.obj(48, GROUND, 'E')
L.obj(1, CAVE_FLOOR, 'V').obj(5, CAVE_FLOOR, 'Q', 'a')  # plano de los engranajes
L.door(10, 13, 19, 'a')
L.obj(14, CAVE_FLOOR, 'G', 'b')
L.obj(18, CAVE_FLOOR, 'G', 'c')                        # terminal de seguridad (2 de 2)
L.door(24, 13, 19, 'c')
L.obj(28, CAVE_FLOOR, 'c').put(31, CAVE_FLOOR, '^^^')
L.door(38, 13, 19, 'd')
L.obj(48, CAVE_FLOOR, 'E')
L.put(3, 13, 'v').put(16, 13, 'v').put(33, 13, 'v').put(44, 13, 'v').put(42, 15, 'ggg').put(6, 16, 'hhh')
L.channel('a', "Engranajes (Nil, con el plano que ve Volt) → abren la compuerta de Volt")
L.channel('b', "Terminal de Volt → abre la puerta de Nil")
L.channel('c', "Palanca de Nil Y terminal de Volt a la vez → abren las dos compuertas de seguridad", require_all=True)
L.channel('d', "Palanca de Nil → abre la compuerta final de Volt")
L.puzzle('a', "Engranajes", "Esclusa del Nucli",
         "Coloca los engranajes como en el plano que tiene Volt.")

# =====================================================================================================
# Nivel 9 · Comunicaciones. Radio y candado con pistas cruzadas y dos tubos.
# =====================================================================================================
L = level("Capítulo 3 · Comunicaciones", 52, "Nucli / Observatori")
L.obj(1, GROUND, 'N').obj(4, GROUND, 'Q', 'a')         # frecuencia apuntada en el cuaderno de papá
L.door(10, 5, 8, 'a')
L.obj(14, GROUND, 'Z', 'b')                            # candado de la caseta de la antena
L.obj(20, GROUND, 'J', 'x')
L.obj(24, GROUND, 'U', 'c')
L.obj(32, GROUND, 'J', 'y')
L.obj(36, GROUND, 'Y', 'd')
L.door(40, 5, 8, 'e')
L.dialogue(44, GROUND, '6', "c3_06_cupula_cerrada", "Nil")
L.put(46, GROUND, 'BB').obj(47, GROUND - 1, 'n')
L.obj(50, GROUND, 'E')
L.obj(1, CAVE_FLOOR, 'V').obj(4, CAVE_FLOOR, 'Q', 'b')  # código del candado en una pantalla
L.obj(7, CAVE_FLOOR, 'Z', 'a')                         # radio de comunicaciones
L.dialogue(9, CAVE_FLOOR, '7', "c3_07_comunicaciones", "Volt")
L.door(12, 13, 19, 'b')
L.obj(16, CAVE_FLOOR, 'F')
L.obj(20, CAVE_FLOOR, 'J', 'x')
L.door(26, 13, 19, 'c')
L.obj(30, CAVE_FLOOR, 'K')
L.obj(32, CAVE_FLOOR, 'J', 'y')
L.door(38, 13, 19, 'd')
L.obj(40, CAVE_FLOOR, 'G', 'e').dialogue(43, CAVE_FLOOR, '8', "c3_08_planta", "Volt")
L.obj(50, CAVE_FLOOR, 'E')
L.put(3, 13, 'v').put(18, 13, 'v').put(34, 13, 'v').put(46, 13, 'v').put(28, 15, 'ggg').put(22, CAVE_FLOOR, 'b')
L.channel('a', "Radio de comunicaciones (Volt, con la frecuencia del cuaderno de Nil) → abre la puerta de Nil")
L.channel('b', "Candado de la antena (Nil, con el código que ve Volt) → abre la compuerta de Volt")
L.channel('c', "Cuadro eléctrico (Nil, con el fusible que sube Volt) → abre la compuerta de Volt")
L.channel('d', "Cerradura (Nil, con la llave que sube Volt) → abre la compuerta de Volt")
L.channel('e', "Terminal de Volt → abre la puerta del observatorio de Nil")
L.puzzle('a', "Radio", "Radio de comunicaciones",
         "Sintoniza la frecuencia que papá apuntó en el cuaderno.")
L.puzzle('b', "Candado", "Candado de la caseta de la antena",
         "El código aparece en una pantalla de la estación, en el mundo de Volt.")

# =====================================================================================================
# Nivel 10 · La cúpula. Cristales, tuberías, engranajes y el último péndulo.
# =====================================================================================================
L = level("Capítulo 3 · La cúpula", 54, "Observatori")
L.obj(1, GROUND, 'N').door(8, 5, 8, 'a')
L.obj(12, GROUND, 'Z', 'b')                            # tuberías de la calefacción del observatorio
L.obj(18, GROUND, 'Z', 'c')                            # engranajes de la cúpula
L.door(24, 5, 8, 'd')
L.put(28, 9, '^^^^^^^^').obj(31, 3, 'P')
L.obj(40, GROUND, 'p', 'e')
L.put(44, GROUND, 'BB').obj(45, GROUND - 1, 'n')
L.dialogue(48, GROUND, '9', "c3_09_hacia_sala", "Cualquiera")
L.obj(51, GROUND, 'E')
L.obj(1, CAVE_FLOOR, 'V').obj(6, 18, 'k', 'a')
L.door(10, 13, 19, 'b')
L.obj(14, CAVE_FLOOR, 'Q', 'c')                        # plano de la cúpula
L.door(20, 13, 19, 'c')
L.obj(25, 18, 'k', 'd')
L.put(29, CAVE_FLOOR, '^^^').obj(33, CAVE_FLOOR, 'c')
L.door(36, 13, 19, 'e')
L.obj(51, CAVE_FLOOR, 'E')
L.put(3, 13, 'v').put(16, 13, 'v').put(30, 13, 'v').put(46, 13, 'v').put(40, 15, 'ggg').put(42, CAVE_FLOOR, 'b')
L.channel('a', "Cristal 1 (Volt con la linterna) → abre la puerta de Nil")
L.channel('b', "Tuberías (Nil) → abren la compuerta de Volt")
L.channel('c', "Engranajes de la cúpula (Nil, con el plano que ve Volt) → abren la compuerta de Volt")
L.channel('d', "Cristal 2 (Volt con la linterna) → abre la puerta de Nil")
L.channel('e', "Palanca de Nil → abre la compuerta final de Volt")
L.puzzle('b', "Tuberias", "Calefacción del observatorio",
         "Gira las tuberías para que el vapor llegue de la caldera al radiador.")
L.puzzle('c', "Engranajes", "Mecanismo de la cúpula",
         "Coloca los engranajes como en el plano de la estación.")

# =====================================================================================================
# Nivel 11 · Final: la Sala de Control. Todos los tipos de puzle y una última compuerta para los dos a la vez.
# =====================================================================================================
L = level("Final · La Sala de Control", 60, "Observatori / Sala de Control")
L.obj(1, GROUND, 'N').dialogue(3, GROUND, '1', "fin_01_puzle", "Nil")
L.obj(5, GROUND, 'Q', 'a')                             # código del candado en el diario
L.door(9, 5, 8, 'a')
L.obj(12, GROUND, 'Z', 'b')                            # memoria
L.door(16, 5, 8, 'c')
L.obj(19, GROUND, 'Q', 'd')                            # frecuencia
L.door(23, 5, 8, 'd')
L.obj(26, GROUND, 'Z', 'e')                            # engranajes
L.door(32, 5, 8, 'f')
L.obj(36, GROUND, 'Z', 'g')                            # tuberías
L.put(39, GROUND, 'BB').obj(40, GROUND - 1, 'n')
L.obj(43, GROUND, 'p', 'h')
L.door(48, 5, 8, 'h')
L.dialogue(52, GROUND, '2', "fin_02_cupula_abierta", "Nil")
L.obj(56, GROUND, 'E')
L.obj(1, CAVE_FLOOR, 'V').obj(6, CAVE_FLOOR, 'Z', 'a')  # candado
L.door(11, 13, 19, 'b')
L.obj(14, CAVE_FLOOR, 'Z', 'c')                        # luces
L.obj(17, CAVE_FLOOR, 'Z', 'd')                        # radio
L.obj(20, CAVE_FLOOR, 'Q', 'e')                        # plano de engranajes
L.door(25, 13, 19, 'e')
L.obj(30, CAVE_FLOOR, 'Z', 'f')                        # deslizante
L.door(35, 13, 19, 'g')
L.obj(38, CAVE_FLOOR, 'c')
L.obj(43, CAVE_FLOOR, 'G', 'h')
L.door(48, 13, 19, 'h')
L.dialogue(52, CAVE_FLOOR, '3', "fin_03_espejos", "Volt")
L.obj(56, CAVE_FLOOR, 'E')
L.put(4, 13, 'v').put(22, 13, 'v').put(40, 13, 'v').put(54, 13, 'v').put(27, 15, 'ggg').put(8, 16, 'hhh')
L.channel('a', "Candado (Volt, con el código del diario de Nil) → abre la puerta de Nil")
L.channel('b', "Memoria (Nil) → abre la compuerta de Volt")
L.channel('c', "Luces (Volt) → abren la puerta de Nil")
L.channel('d', "Radio (Volt, con la frecuencia que lee Nil) → abre la puerta de Nil")
L.channel('e', "Engranajes (Nil, con el plano que ve Volt) → abren la compuerta de Volt")
L.channel('f', "Deslizante (Volt) → abre la puerta de Nil")
L.channel('g', "Tuberías (Nil) → abren la compuerta de Volt")
L.channel('h', "Palanca de Nil Y terminal de Volt a la vez → abren la cúpula y la Sala de Control", require_all=True)
L.puzzle('a', "Candado", "Candado de la Sala de Control", "Papá dejó el código en su diario.")
L.puzzle('b', "Memoria", "Memoria de los espejos", "Repite el orden en que se encienden los espejos.")
L.puzzle('c', "Luces", "Luces del eje central", "Enciende todos los paneles del eje.")
L.puzzle('d', "Radio", "Antena del observatorio", "Sintoniza la frecuencia que encuentre Nil.")
L.puzzle('e', "Engranajes", "Motor de la cúpula", "Coloca los engranajes como en el plano.")
L.puzzle('f', "Deslizante", "Mapa del valle", "Ordena las piezas del mapa del valle.")
L.puzzle('g', "Tuberias", "Refrigeración de los espejos", "Lleva el agua fría de la entrada a la salida.")



# =====================================================================================================
# Tramos de recorrido: hacen cada nivel más largo y más movido. Se INSERTAN columnas en dos sitios del
# nivel (hacia el 40 % y justo antes de la salida) y en ellas se dibuja un recorrido distinto para cada
# personaje según el mundo (zona) del nivel. Elementos dinámicos nuevos:
#   '_'  recorrido de una plataforma móvil (va y viene por encima de los pinchos)
#   'u'  plataforma que se derrumba un momento después de pisarla (y vuelve a salir)
#   'i'  estalactita que cae cuando alguien pasa debajo (y vuelve a crecer)
# El tramo del final, además, tiene una "puerta doble": una palanca de Nil abre la compuerta de Volt y una
# consola de espejos (o un terminal) de Volt abre la puerta de Nil.
# =====================================================================================================
DEFAULT_COL = ['.'] * 9 + ['=', '#', '#', 'R'] + ['.'] * 7 + ['r', 'R']
SOLID = set('#BRrmM=')


def default_col(L):
    """La columna 'normal' de este nivel: en cada fila, el terreno que más se repite (aire, hierba, tierra, roca)."""
    if getattr(L, '_default', None) is None or len(L._default) != len(L.g):
        cols = []
        for row in L.g:
            counts = {}
            for c in row:
                if c in '.=#Rr':
                    counts[c] = counts.get(c, 0) + 1
            best = max(counts, key=counts.get) if counts else '.'
            cols.append(best if best == '.' or counts[best] >= 0.7 * len(row) else '.')
        L._default = cols
    return L._default


def standard_column(L, x):
    """Columna 'normal': suelo, tierra y roca donde tocan y nada sólido en el aire ni en la cueva
    (la decoración y los números de diálogo no molestan)."""
    d = default_col(L)
    for r in range(len(L.g)):
        c = L.g[r][x]
        if d[r] != '.':
            if c != d[r]:
                return False
        elif c in SOLID or c in 'DH:~w|TPe-':
            return False
    return True


def crosses(L, x):
    """¿Hay algo horizontal (agua, montacargas, trampilla, cable, decoración ancha) que cruce entre x-1 y x?"""
    for r in range(len(L.g)):
        a, b = L.g[r][x - 1], L.g[r][x]
        if a == b and a not in '.=#Rr':
            return True
        wa, wb = L.wires[r][x - 1], L.wires[r][x]
        if wa != '.' and wa == wb:
            return True
    return False


def insert_cols(L, x, n):
    """Mete n columnas 'normales' antes de la columna x (todo lo de la derecha se desplaza)."""
    d = default_col(L)
    for r in range(len(L.g)):
        L.g[r][x:x] = [d[r]] * n
        L.wires[r][x:x] = ['.'] * n
    L.w += n


def nil_floor(L, x):
    for r in range(0, 12):
        if L.g[r][x] in '=#B':
            return r
    return 9


def cave_floor(L, x):
    for r in range(13, len(L.g)):
        if L.g[r][x] in 'rRMm':
            return r
    return 20


# ---- piezas del bosque (Nil). f = fila del suelo (hierba), Nil anda por f-1 ----
def n_spike_gap(L, x, f):          # zanja con pinchos: se salta (3 de ancho)
    L.put(x + 1, f, '^^^'); return 5

def n_pool(L, x, f):               # poza: Nil la cruza nadando
    L.put(x + 1, f, '~~~~~~').put(x + 1, f + 1, 'wwwwww'); return 8

def n_crumble(L, x, f):            # puente que se derrumba: hay que correr
    L.put(x + 1, f, '^^^^^^').put(x + 1, f - 1, 'uuuuuu'); return 8

def n_moving(L, x, f):             # plataforma móvil sobre pinchos
    L.put(x + 1, f, '^^^^^^^^^').put(x + 1, f - 1, '_________'); return 11

def n_stairs(L, x, f):             # escalones de piedra y plataforma de madera sobre pinchos
    L.put(x + 1, f - 1, 'B').vput(x + 2, f - 2, 'BB').vput(x + 3, f - 3, 'BBB')
    L.put(x + 4, f - 4, '---').put(x + 4, f, '^^^'); return 9

def n_rope(L, x, f):               # muro alto: se sube por la cuerda
    L.vput(x + 2, f - 5, 'T||||').rect(x + 3, x + 4, f - 4, f - 1, 'B'); return 7

def n_checkpoint(L, x, f):
    L.put(x + 1, f - 1, 'C'); return 3


# ---- piezas de la estación (Volt). f = fila del suelo de la cueva, Volt anda por f-1 ----
def v_ceiling(L, x, f):            # suelo de pinchos: Volt cruza por el techo
    L.put(x + 1, f - 1, '^^^^^^'); return 8

def v_moving(L, x, f):             # plataforma móvil (con pinchos arriba y abajo: no vale el techo)
    L.put(x + 1, f - 1, '^^^^^^^^^').put(x + 1, f - 2, '_________').put(x + 1, 13, '^^^^^^^^^'); return 11

def v_crumble(L, x, f):            # pasarela que se derrumba
    L.put(x + 1, f - 1, '^^^^^^').put(x + 1, f - 2, 'uuuuuu').put(x + 1, 13, '^^^^^^'); return 8

def v_ladder(L, x, f):             # muro de metal con escalera
    L.vput(x + 3, f - 6, 'eeeeee').rect(x + 4, x + 5, f - 5, f - 1, 'M'); return 8

def v_stalactites(L, x, f):        # estalactitas que caen al pasar
    L.put(x + 1, 13, 'i.i.i.i'); return 9

def v_charger(L, x, f):
    L.put(x + 1, f - 1, 'c'); return 3


# ---- trampas que matan, enemigos y muelles (Mechanics/Traps.cs) ----
# Bosque (Nil)
def n_saws(L, x, f):               # sierra que rueda por el suelo: hay que saltarla a tiempo
    L.put(x + 1, f - 1, 'xxxxxx'); return 8

def n_fire(L, x, f):               # boquillas de fuego: pasar cuando se apagan
    L.put(x + 1, f - 1, 'j...j...j'); return 11

def n_crusher(L, x, f):            # prensas colgadas de una viga: tiemblan y caen
    L.put(x + 1, f - 5, 'BBBBBBB')
    L.put(x + 2, f - 4, 'z').put(x + 5, f - 4, 'z'); return 9

def n_beetle(L, x, f):             # escarabajo que patrulla: se le pisa la cabeza o se salta
    L.put(x + 1, f - 1, 'yyyyyyy'); return 9

def n_spring(L, x, f):             # muro alto: solo se sube con el muelle
    L.put(x + 2, f - 1, 'q').rect(x + 3, x + 4, f - 4, f - 1, 'B'); return 7


# Estación (Volt)
def v_lasers(L, x, f):             # láseres de techo a suelo: pasar cuando se apagan
    L.vput(x + 2, 13, 'l' * (f - 13)).vput(x + 5, 13, 'l' * (f - 13)); return 8

def v_saw(L, x, f):                # sierra por el suelo (o se pasa por el techo... si no hay pinchos)
    L.put(x + 1, f - 1, 'xxxxxx').put(x + 1, 13, '^^^^^^'); return 8

def v_crusher(L, x, f):            # prensas que bajan del techo hasta el suelo
    L.put(x + 2, 13, 'z').put(x + 5, 13, 'z'); return 8

def v_drone(L, x, f):              # dron que vuela de un lado a otro, subiendo y bajando
    L.put(x + 1, f - 2, 'yyyyyyy'); return 9


# ---- herramientas (idea 4): gancho de Nil (F) e imán de Volt (G) ----
def n_hook(L, x, f):               # zanja de pinchos demasiado ancha: el gancho a la anilla 'O' y saltar desde ella
    L.put(x + 1, f, '^' * 7).put(x + 4, f - 4, 'O'); return 10

def n_hook_chain(L, x, f):         # dos anillas seguidas: de una a otra sin tocar el suelo
    L.put(x + 1, f, '^' * 11).put(x + 3, f - 4, 'O').put(x + 8, f - 4, 'O'); return 14

def v_magnet(L, x, f):             # foso de 4 con pinchos (también en el techo): Volt atrae la caja de metal
    L.put(x + 2, f, '^^^^').put(x + 2, 13, '^^^^').put(x + 6, f - 1, 'A'); return 9   # y cae al foso: hace de escalón


NIL_TRAPS = [n_saws, n_beetle, n_fire, n_spring, n_crusher]
VOLT_TRAPS = [v_lasers, v_drone, v_saw, v_crusher]


NIL_SETS = {
    'bosque':  [n_spike_gap, n_pool, n_crumble, n_stairs, n_moving],
    'cresta':  [n_rope, n_spike_gap, n_moving, n_crumble, n_stairs],
    'minas':   [n_pool, n_stairs, n_crumble, n_moving, n_spike_gap],
    'cima':    [n_crumble, n_spike_gap, n_rope, n_moving, n_stairs],
    'nucli':   [n_stairs, n_moving, n_spike_gap, n_crumble, n_rope],
    'observatori': [n_moving, n_rope, n_crumble, n_stairs, n_spike_gap],
}
VOLT_SETS = {
    'bosque':  [v_ceiling, v_ladder, v_moving, v_stalactites, v_crumble],
    'cresta':  [v_stalactites, v_ceiling, v_crumble, v_ladder, v_moving],
    'minas':   [v_stalactites, v_moving, v_ceiling, v_crumble, v_ladder],
    'cima':    [v_ceiling, v_crumble, v_stalactites, v_moving, v_ladder],
    'nucli':   [v_moving, v_ladder, v_crumble, v_ceiling, v_stalactites],
    'observatori': [v_crumble, v_moving, v_ladder, v_stalactites, v_ceiling],
}


def theme_of(L):
    z = L.zone
    for key, name in (('Bosc', 'bosque'), ('Carena', 'cresta'), ('Mines', 'minas'), ('Cim', 'cima'),
                      ('Sala', 'observatori'), ('Observatori', 'observatori'), ('Nucli', 'nucli')):
        if key in z:
            return name
    return 'bosque'


def measure(pieces):
    """Ancho de una lista de piezas (se dibujan en un nivel de prueba)."""
    test = Level('prueba', 200, '')
    x, total = 2, 0
    for piece in pieces:
        w = piece(test, x, 9 if piece.__name__.startswith('n_') else 20)
        x += w; total += w
    return total


def draw_row(L, x, pieces, floor_of):
    for piece in pieces:
        x += piece(L, x, floor_of(L, x))
    return x


def find_clean(L, lo, hi, prefer, ok=None):
    cands = [x for x in range(max(lo, 2), min(hi, L.w - 1))
             if standard_column(L, x - 1) and not crosses(L, x) and (ok is None or ok(x))]
    if not cands:
        raise SystemExit('No hay sitio para insertar un tramo en ' + L.name)
    return min(cands, key=lambda x: abs(x - prefer))


def exit_col(L):
    return min(x for r in range(len(L.g)) for x in range(L.w) if L.g[r][x] == 'E')


def add_courses(L, index, gate_kind, exit_window=26):
    theme = theme_of(L)
    nset, vset = NIL_SETS[theme], VOLT_SETS[theme]
    pick = lambda lst, k: lst[(index + k) % len(lst)]

    # ---- Tramo 1 (hacia el 40 % del nivel) ----
    nil1 = [n_checkpoint, pick(nset, 0), pick(nset, 1), pick(nset, 2)]
    volt1 = [v_charger, pick(vset, 0), pick(vset, 1), pick(vset, 2)]
    n = max(measure(nil1), measure(volt1)) + 2
    x = find_clean(L, 8, exit_col(L) - 4, int(L.w * 0.4))
    insert_cols(L, x, n)
    draw_row(L, x, nil1, nil_floor)
    draw_row(L, x, volt1, cave_floor)

    # ---- Tramo 2 (antes de la salida), con la puerta doble ----
    nil2 = [pick(nset, 3), pick(nset, 4)]
    volt2 = [pick(vset, 3), pick(vset, 4)]
    # Nil: palanca (t) · recorrido · puerta (s).   Volt: consola/terminal (s) · recorrido · compuerta (t)
    body = max(measure(nil2), measure(volt2))
    n = body + 12
    ex = exit_col(L)
    x = find_clean(L, ex - exit_window, ex, ex - 2)
    insert_cols(L, x, n)
    fn, fv = nil_floor(L, x), cave_floor(L, x)
    L.put(x + 1, fn - 1, 'C').obj(x + 3, fn - 1, 'p', 't')
    draw_row(L, x + 4, nil2, nil_floor)
    L.door(x + n - 4, fn - 4, fn - 1, 's')
    L.put(x + 1, fv - 1, 'c').obj(x + 3, fv - 1, 'Z' if gate_kind == 'espejos' else 'G', 's')
    draw_row(L, x + 4, volt2, cave_floor)
    L.door(x + n - 4, 13, fv - 1, 't')
    if gate_kind == 'espejos':
        L.channel('s', "Consola de espejos (Volt guía el láser de la linterna) → abre la última puerta de Nil")
        L.puzzle('s', "Espejos", "Espejos del láser",
                 "Volt apunta la linterna al primer espejo. Gira los espejos para que la luz llegue al receptor.")
    else:
        L.channel('s', "Terminal de Volt → abre la última puerta de Nil")
    L.channel('t', "Palanca de Nil → abre la última compuerta de Volt")


def add_traps(L, index, where, count, hi=None):
    """Tramo de trampas: punto de control y cargador al principio, luego `count` piezas peligrosas en cada mundo."""
    pick = lambda lst, k: lst[(index + k) % len(lst)]
    nil = [n_checkpoint] + [pick(NIL_TRAPS, k) for k in range(count)]
    volt = [v_charger] + [pick(VOLT_TRAPS, k) for k in range(count)]
    n = max(measure(nil), measure(volt)) + 2
    # Sin puertas ni objetos importantes justo después: desde lo alto del muro del muelle se podría saltar una puerta.
    clear = lambda x: not any(L.g[r][c] in 'DH:' for r in range(0, 9) for c in range(x, min(x + 12, L.w)))
    x = find_clean(L, 8, hi if hi is not None else exit_col(L) - 4, int(L.w * where), clear)
    insert_cols(L, x, n)
    draw_row(L, x, nil, nil_floor)
    draw_row(L, x, volt, cave_floor)
    return x


def add_tools(L, index, where, hi):
    """Tramo de herramientas: el gancho de Nil arriba y el imán de Volt abajo."""
    nil = [n_checkpoint, n_hook if index % 2 == 0 else n_hook_chain]
    volt = [v_charger, v_magnet]
    n = max(measure(nil), measure(volt)) + 2
    clear = lambda x: not any(L.g[r][c] in 'DH:' for r in range(len(L.g)) for c in range(max(0, x - 3), min(x + n + 3, L.w)))
    x = find_clean(L, 8, hi, int(L.w * where), clear)
    insert_cols(L, x, n)
    draw_row(L, x, nil, nil_floor)
    draw_row(L, x, volt, cave_floor)
    return x


GATES = ['terminal', 'espejos', 'espejos', 'terminal', 'espejos', 'terminal', 'espejos', 'terminal', 'espejos', 'espejos']
for i, lv in enumerate(LEVELS):
    add_courses(lv, i, GATES[i])
    gate = exit_col(lv) - 40          # el tramo de la puerta doble queda a la derecha: no se toca
    add_traps(lv, i, 0.22, 2, hi=gate)
    add_traps(lv, i + 2, 0.68, 3, hi=exit_col(lv) - 40)
    add_tools(lv, i, 0.5, exit_col(lv) - 40)


# =====================================================================================================
# Nivel 12 · Huida (idea 5). La cúpula se ha abierto y la estación se derrumba: hay que salir contrarreloj.
# Todo va por turnos: cada uno abre el paso del otro, sin parar (palanca → terminal → placa → cristal...),
# y por el camino el gancho, el imán, un puente que cae, estalactitas, sierras y láseres.
# =====================================================================================================
L = level("Huida · La estación se derrumba", 66, "Observatori / Sala de Control")
L.time_limit = 200
# Bosque (Nil)
L.obj(1, GROUND, 'N')
L.obj(5, GROUND, 'p', 'a')                       # palanca: abre la compuerta 1 de Volt
L.door(9, 5, 8, 'b')                             # puerta 1 de Nil (la abre el terminal de Volt)
L.put(12, 9, '^^^^^^').put(12, 8, 'uuuuuu')     # pasarela que se derrumba sobre pinchos
L.obj(20, GROUND, 'o', 'c')                      # placa: mientras Nil la pisa, la compuerta 2 de Volt está abierta
L.door(24, 5, 8, 'd')                            # puerta 2 de Nil (la abre el cristal de Volt)
n_hook_chain(L, 26, 9)                           # dos anillas sobre un foso de pinchos (x27..37)
L.put(41, GROUND, 'C')
L.obj(44, GROUND, 'p', 'e')                      # palanca: abre la compuerta 3 de Volt
L.door(48, 5, 8, 'f')                            # puerta 3 de Nil (la abre el último terminal de Volt)
L.put(51, GROUND, 'xxxxxx')                      # sierra
L.obj(62, GROUND, 'E')
# Cueva (Volt)
L.obj(1, CAVE_FLOOR, 'V').obj(3, CAVE_FLOOR, 'c')
L.door(8, 13, 19, 'a')                           # compuerta 1 (la palanca de Nil)
L.obj(11, CAVE_FLOOR, 'G', 'b')                  # terminal: abre la puerta 1 de Nil
L.put(14, 13, 'i.i.i')                           # estalactitas que caen
L.door(22, 13, 19, 'c')                          # compuerta 2 (la placa de Nil)
L.obj(25, 18, 'k', 'd')                          # cristal: abre la puerta 2 de Nil
L.obj(28, CAVE_FLOOR, 'c')
v_magnet(L, 30, 20)                              # foso con la caja de metal (x32..35, caja en x36)
L.door(42, 13, 19, 'e')                          # compuerta 3 (la palanca de Nil)
L.obj(45, CAVE_FLOOR, 'G', 'f')                  # terminal: abre la puerta 3 de Nil
L.vput(50, 13, 'l' * 7).vput(54, 13, 'l' * 7)   # láseres
L.obj(62, CAVE_FLOOR, 'E')
L.put(5, 15, 'hhh').put(58, 16, 'ggg')
L.channel('a', "Palanca de Nil → abre la primera compuerta de Volt")
L.channel('b', "Terminal de Volt → abre la primera puerta de Nil")
L.channel('c', "Placa de Nil (mientras la pisa) → abre la segunda compuerta de Volt")
L.channel('d', "Cristal de Volt (con la linterna) → abre la segunda puerta de Nil")
L.channel('e', "Palanca de Nil → abre la tercera compuerta de Volt")
L.channel('f', "Terminal de Volt → abre la tercera puerta de Nil")


def write(path):
    head = '''// ARCHIVO GENERADO por Tools/niveles_finales.py: no lo edites a mano, cambia el script y vuelve a ejecutarlo.
// Niveles nuevos de la versión final (del 2 en adelante). Los dos primeros siguen en LevelLibrary.cs.
using EntreDosMons.Dialogue;

namespace EntreDosMons.Levels
{
    public static partial class LevelLibrary
    {
        static LevelDefinition[] FinalLevels()
        {
            return new[]
            {
'''
    tail = '''            };
        }
    }
}
'''
    body = '\n\n'.join(lv.to_cs() for lv in LEVELS)
    with open(path, 'w', encoding='utf-8') as f:
        f.write(head + body + '\n' + tail)
    print('Escritos %d niveles en %s' % (len(LEVELS), path))


if __name__ == '__main__':
    here = os.path.dirname(os.path.abspath(__file__))
    write(os.path.join(here, '..', 'Assets', 'Scripts', 'Levels', 'LevelLibraryFinal.cs'))
