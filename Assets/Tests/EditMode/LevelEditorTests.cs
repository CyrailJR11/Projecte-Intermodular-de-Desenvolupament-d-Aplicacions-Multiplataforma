using NUnit.Framework;
using EntreDosMons.Levels;
using EntreDosMons.Levels.Validation;

namespace EntreDosMons.Tests
{
    // Pruebas del editor de niveles (idea 7): el formato del archivo, que un archivo manipulado no entra,
    // y que un nivel hecho con el editor se valida con el mismo simulador que los niveles del juego.
    public class LevelEditorTests
    {
        [Test]
        public void NivelNuevoSePuedeTerminar()
        {
            var r = LevelValidator.Validate(new CustomLevel().ToDefinition(), checkNecessity: false);
            Assert.IsNotNull(r.Result);
            Assert.IsTrue(r.Result.Solved, r.ToText());
        }

        [Test]
        public void PalancaAbreCompuertaDeLaCueva()
        {
            var c = new CustomLevel();
            for (int y = 13; y <= 19; y++) Assert.IsTrue(c.Paint(20, y, LevelLegend.Door, 'b', out _));
            Assert.IsTrue(c.Paint(10, CustomLevel.Ground, LevelLegend.Lever, 'b', out _));
            var r = LevelValidator.Validate(c.ToDefinition());
            Assert.IsTrue(r.Result.Solved, r.ToText());
            Assert.IsTrue(r.Info.Exists(i => i.Contains("palanca (10,8)")), "la palanca tiene que ser imprescindible");
        }

        [Test]
        public void GuardarYCargarDaLoMismo()
        {
            var c = new CustomLevel(52) { Name = "Prueba", Zone = 3 };
            c.Paint(12, CustomLevel.CaveFloor, LevelLegend.MetalBox, 'a', out _);
            c.Paint(14, CustomLevel.Ground, LevelLegend.Plate, 'd', out _);
            string text = c.ToText();
            Assert.IsTrue(CustomLevel.TryParse(text, out CustomLevel back, out string error), error);
            Assert.AreEqual(text, back.ToText());
            Assert.AreEqual(52, back.Width);
            Assert.AreEqual('d', back.WireAt(14, CustomLevel.Ground));
        }

        [Test]
        public void ArchivoManipuladoNoEntra()
        {
            string good = new CustomLevel().ToText();
            Assert.IsFalse(CustomLevel.TryParse(null, out _, out _));
            Assert.IsFalse(CustomLevel.TryParse("hola", out _, out _));
            Assert.IsFalse(CustomLevel.TryParse(good.Replace("MAPA\n.", "MAPA\nZ"), out _, out _), "consola de puzle no permitida");
            Assert.IsFalse(CustomLevel.TryParse(good.Replace("zona: 0", "zona: 99"), out _, out _));
            Assert.IsFalse(CustomLevel.TryParse(good + new string('.', CustomLevel.MaxFileChars), out _, out _), "archivo enorme");
            Assert.IsFalse(CustomLevel.TryParse(good.Replace("N", "."), out _, out _), "sin Nil");
        }

        [Test]
        public void NombreSeLimpia()
        {
            Assert.AreEqual("bhola", CustomLevel.CleanName("<b>hola"));
            Assert.AreEqual("Mi nivel", CustomLevel.CleanName("<<>>"));
            Assert.LessOrEqual(CustomLevel.CleanName(new string('a', 200)).Length, CustomLevel.MaxNameLength);
        }

        [Test]
        public void SoloDosSalidasYUnNil()
        {
            var c = new CustomLevel();
            Assert.IsFalse(c.Paint(5, CustomLevel.Ground, LevelLegend.Exit, 'a', out string why));
            Assert.IsNotNull(why);
            c.Paint(6, CustomLevel.Ground, LevelLegend.NilSpawn, 'a', out _);
            Assert.AreEqual(1, c.Count(LevelLegend.NilSpawn));
        }
    }
}
