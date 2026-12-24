using System.Collections.Generic;
using System.Text;

namespace EntreDosMons.Levels
{
    // Editor de niveles (idea 7): un nivel hecho por el jugador.
    // Es la misma plantilla que los niveles del juego (22 filas: bosque arriba, cueva abajo) y se convierte en un
    // LevelDefinition normal, así que se valida con el LevelValidator y se juega con el LevelBuilder como cualquier otro.
    //
    // Se guarda en un archivo de texto sencillo (ver ToText / TryParse). Al cargarlo se comprueba TODO
    // (tamaño, caracteres, nombre), porque es un archivo que cualquiera puede editar a mano o descargar.
    // [POO · Encapsulamiento] La cuadrícula solo se cambia con Paint / Erase, que mantienen el mapa coherente.
    public sealed class CustomLevel
    {
        public const int Rows = 22;
        public const int MinWidth = 16;
        public const int MaxWidth = 96;
        public const int DefaultWidth = 40;
        public const int MaxNameLength = 32;
        public const int MaxFileChars = 2 * Rows * (MaxWidth + 2) + 512;
        public const string Header = "EDM-NIVEL 1";

        public const int Ground = 8, CaveFloor = 19;   // filas por las que andan Nil y Volt (como en los niveles del juego)

        // Zonas (mundos) que se pueden elegir: cambian el cielo, los colores y la música.
        public static readonly string[] Zones = { "Bosc de les Arrels", "Carena del Vent", "Mines de Cristall", "Cim Glaçat", "Nucli", "Observatori" };

        // Herramientas del editor: carácter del mapa y nombre (en castellano; la interfaz lo traduce con L.T).
        public static readonly KeyValuePair<char, string>[] Tools =
        {
            T('.', "Borrar"), T('#', "Tierra"), T('=', "Hierba"), T('R', "Roca"), T('r', "Suelo de la cueva"), T('B', "Bloque"),
            T('-', "Plataforma de madera"), T('e', "Escalera"), T('^', "Pinchos"), T('X', "Caja de madera"), T('A', "Caja de metal"),
            T('O', "Anilla del gancho"), T('p', "Palanca (Nil)"), T('G', "Terminal (Volt)"), T('o', "Placa de presión"),
            T('k', "Cristal (linterna de Volt)"), T('D', "Compuerta"), T('C', "Hoguera (punto de control)"), T('c', "Cargador de Volt"),
            T('q', "Muelle"), T('u', "Plataforma que se derrumba"), T('i', "Estalactita"), T('x', "Sierra"), T('l', "Láser"),
            T('j', "Llamarada"), T('y', "Enemigo"), T('N', "Nil (inicio)"), T('V', "Volt (inicio)"), T('E', "Salida"),
        };

        static KeyValuePair<char, string> T(char c, string n) => new KeyValuePair<char, string>(c, n);

        // Casillas que llevan cable (fuentes y receptores de señal).
        public static bool IsWired(char c) =>
            c == LevelLegend.Lever || c == LevelLegend.Terminal || c == LevelLegend.Plate || c == LevelLegend.Crystal || c == LevelLegend.Door;

        public static bool IsAllowed(char c)
        {
            foreach (var t in Tools) if (t.Key == c) return true;
            return false;
        }

        public static string ToolName(char c)
        {
            foreach (var t in Tools) if (t.Key == c) return t.Value;
            return "?";
        }

        public static bool IsChannel(char c) => c >= 'a' && c <= 'f';

        char[,] map, wires;
        public int Width { get; private set; }
        string name = "Mi nivel";
        public string Name { get => name; set => name = CleanName(value); }
        int zone;
        public int Zone { get => zone; set => zone = ((value % Zones.Length) + Zones.Length) % Zones.Length; }

        public CustomLevel(int width = DefaultWidth)
        {
            Width = Clamp(width, MinWidth, MaxWidth);
            map = new char[Width, Rows];
            wires = new char[Width, Rows];
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Rows; y++) { map[x, y] = BaseAt(y); wires[x, y] = '.'; }
            map[1, Ground] = LevelLegend.NilSpawn;
            map[1, CaveFloor] = LevelLegend.VoltSpawn;
            map[Width - 3, Ground] = LevelLegend.Exit;
            map[Width - 3, CaveFloor] = LevelLegend.Exit;
        }

        // Lo que hay en una fila de la plantilla cuando está vacía (borrar vuelve a esto).
        public static char BaseAt(int row)
        {
            if (row == 9) return '=';
            if (row == 10 || row == 11) return '#';
            if (row == 12 || row == 21) return 'R';
            if (row == 20) return 'r';
            return '.';
        }

        public char At(int x, int row) => Inside(x, row) ? map[x, row] : '.';
        public char WireAt(int x, int row) => Inside(x, row) ? wires[x, row] : '.';
        public bool Inside(int x, int row) => x >= 0 && x < Width && row >= 0 && row < Rows;

        // Pone una herramienta en una casilla. Nil y Volt solo pueden estar una vez (se mueven); salidas, como mucho 2.
        // Devuelve false (y un motivo) si no se puede.
        public bool Paint(int x, int row, char tool, char channel, out string reason)
        {
            reason = null;
            if (!Inside(x, row)) { reason = "Fuera del mapa."; return false; }
            if (!IsAllowed(tool)) { reason = "Esa herramienta no existe."; return false; }
            if (tool == '.') { Erase(x, row); return true; }
            if (tool == LevelLegend.Exit && map[x, row] != LevelLegend.Exit && Count(LevelLegend.Exit) >= 2)
            { reason = "Ya hay dos salidas (una para cada uno). Borra una antes."; return false; }
            if (tool == LevelLegend.NilSpawn || tool == LevelLegend.VoltSpawn) Replace(tool);
            map[x, row] = tool;
            wires[x, row] = IsWired(tool) ? (IsChannel(channel) ? channel : 'a') : '.';
            return true;
        }

        public void Erase(int x, int row)
        {
            if (!Inside(x, row)) return;
            map[x, row] = BaseAt(row);
            wires[x, row] = '.';
        }

        void Replace(char c)
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Rows; y++)
                    if (map[x, y] == c) Erase(x, y);
        }

        public int Count(char c)
        {
            int n = 0;
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Rows; y++)
                    if (map[x, y] == c) n++;
            return n;
        }

        // Más ancho o más estrecho (por la derecha). Las salidas que queden fuera se pierden: el validador lo avisa.
        public void Resize(int newWidth)
        {
            newWidth = Clamp(newWidth, MinWidth, MaxWidth);
            if (newWidth == Width) return;
            var m = new char[newWidth, Rows];
            var w = new char[newWidth, Rows];
            for (int x = 0; x < newWidth; x++)
                for (int y = 0; y < Rows; y++)
                {
                    m[x, y] = x < Width ? map[x, y] : BaseAt(y);
                    w[x, y] = x < Width ? wires[x, y] : '.';
                }
            map = m; wires = w; Width = newWidth;
        }

        // ---------- Convertir en un nivel del juego ----------
        public LevelDefinition ToDefinition()
        {
            var rows = new string[Rows];
            var wireRows = new string[Rows];
            var used = new SortedSet<char>();
            for (int y = 0; y < Rows; y++)
            {
                var a = new StringBuilder(Width);
                var b = new StringBuilder(Width);
                for (int x = 0; x < Width; x++)
                {
                    a.Append(map[x, y]);
                    b.Append(wires[x, y]);
                    if (IsChannel(wires[x, y])) used.Add(wires[x, y]);
                }
                rows[y] = a.ToString();
                wireRows[y] = b.ToString();
            }
            var channels = new List<ChannelInfo>();
            foreach (char c in used) channels.Add(new ChannelInfo(c, "Canal " + c));
            return new LevelDefinition("Taller · " + Name, rows, wireRows, channels.ToArray(), null, null, Zones[Zone]);
        }

        // ---------- Archivo ----------
        public string ToText()
        {
            var sb = new StringBuilder();
            sb.Append(Header).Append('\n');
            sb.Append("nombre: ").Append(Name).Append('\n');
            sb.Append("zona: ").Append(Zone).Append('\n');
            sb.Append("MAPA\n");
            for (int y = 0; y < Rows; y++) { for (int x = 0; x < Width; x++) sb.Append(map[x, y]); sb.Append('\n'); }
            sb.Append("CABLES\n");
            for (int y = 0; y < Rows; y++) { for (int x = 0; x < Width; x++) sb.Append(wires[x, y]); sb.Append('\n'); }
            return sb.ToString();
        }

        // Lee un archivo de nivel. No confía en nada: si algo no cuadra, devuelve false y dice por qué.
        public static bool TryParse(string text, out CustomLevel level, out string error)
        {
            level = null;
            error = null;
            if (string.IsNullOrEmpty(text)) { error = "El archivo está vacío."; return false; }
            if (text.Length > MaxFileChars) { error = "El archivo es demasiado grande."; return false; }
            string[] lines = text.Replace("\r", "").Split('\n');
            int i = 0;
            if (lines.Length < 4 + 2 * Rows || lines[i++] != Header) { error = "No es un archivo de nivel de Entre Dos Mundos."; return false; }
            if (!lines[i].StartsWith("nombre: ")) { error = "Falta el nombre del nivel."; return false; }
            string nm = lines[i++].Substring(8);
            if (!lines[i].StartsWith("zona: ") || !int.TryParse(lines[i].Substring(6), out int zn) || zn < 0 || zn >= Zones.Length)
            { error = "La zona del nivel no es válida."; return false; }
            i++;
            if (lines[i++] != "MAPA") { error = "Falta el mapa."; return false; }
            int width = lines[i].Length;
            if (width < MinWidth || width > MaxWidth) { error = $"El ancho tiene que estar entre {MinWidth} y {MaxWidth} casillas."; return false; }

            var lv = new CustomLevel(width) { Name = nm, Zone = zn };
            for (int y = 0; y < Rows; y++, i++)
            {
                string row = lines[i];
                if (row.Length != width) { error = $"La fila {y + 1} del mapa no mide lo mismo que las demás."; return false; }
                for (int x = 0; x < width; x++)
                {
                    if (!IsAllowed(row[x])) { error = $"Carácter no permitido en el mapa (fila {y + 1}, columna {x + 1})."; return false; }
                    lv.map[x, y] = row[x];
                }
            }
            if (lines[i++] != "CABLES") { error = "Faltan los cables."; return false; }
            for (int y = 0; y < Rows; y++, i++)
            {
                string row = lines[i];
                if (row.Length != width) { error = $"La fila {y + 1} de los cables no mide lo mismo que el mapa."; return false; }
                for (int x = 0; x < width; x++)
                {
                    char c = row[x];
                    if (c != '.' && !IsChannel(c)) { error = $"Cable no válido (fila {y + 1}, columna {x + 1})."; return false; }
                    lv.wires[x, y] = IsWired(lv.map[x, y]) ? (c == '.' ? 'a' : c) : '.';
                }
            }
            if (lv.Count(LevelLegend.NilSpawn) != 1 || lv.Count(LevelLegend.VoltSpawn) != 1)
            { error = "Tiene que haber un Nil y un Volt."; return false; }
            if (lv.Count(LevelLegend.Exit) > 2) { error = "Hay más de dos salidas."; return false; }
            level = lv;
            return true;
        }

        // Nombre limpio: solo letras, números, espacios y algunos signos; sin saltos de línea ni etiquetas <...>.
        public static string CleanName(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Mi nivel";
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if (sb.Length >= MaxNameLength) break;
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.' || c == ',' || c == '!' || c == '?' || c == '\'')
                    sb.Append(c);
            }
            string r = sb.ToString().Trim();
            return r.Length == 0 ? "Mi nivel" : r;
        }

        static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
    }
}
