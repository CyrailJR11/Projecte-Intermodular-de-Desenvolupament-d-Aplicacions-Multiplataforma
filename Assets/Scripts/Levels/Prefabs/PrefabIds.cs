namespace EntreDosMons.Levels
{
    // Nombres de los prefabs de Assets/Resources/Prefabs. El LevelBuilder instancia uno por cada objeto del mapa.
    public static class PrefabIds
    {
        public const string Folder = "Prefabs";   // dentro de Resources

        public const string Nil = "Nil";
        public const string Volt = "Volt";
        public const string Box = "Caja";
        public const string MetalBox = "CajaMetal";
        public const string Lever = "Valvula";
        public const string Terminal = "Terminal";
        public const string Plate = "PlacaPresion";
        public const string Crystal = "Cristal";
        public const string Door = "Compuerta";
        public const string Lift = "Montacargas";
        public const string Charger = "Cargador";
        public const string Checkpoint = "Hoguera";
        public const string Exit = "Salida";
        public const string Swing = "CuerdaPendulo";
        public const string Spikes = "Pinchos";
        // Versión final: puzles, objetos e inventario.
        public const string Console = "ConsolaPuzle";
        public const string KeyLock = "Cerradura";
        public const string FuseBox = "CuadroElectrico";
        public const string Key = "Llave";
        public const string Fuse = "Fusible";
        public const string Clue = "Pista";
        public const string Tube = "TuboNeumatico";
        public const string Page = "PaginaCuaderno";

        public static readonly string[] All =
        {
            Nil, Volt, Box, Lever, Terminal, Plate, Crystal, Door, Lift, Charger, Checkpoint, Exit, Swing, Spikes,
            Console, KeyLock, FuseBox, Key, Fuse, Clue, Tube, Page, MetalBox,
        };
    }
}
