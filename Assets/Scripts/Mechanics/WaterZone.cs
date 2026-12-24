using UnityEngine;

namespace EntreDosMons.Mechanics
{
    // Zona de agua (la crea el LevelBuilder con los '~' y 'w' del mapa). No usa físicas: los personajes
    // preguntan si su centro o su cabeza están dentro de algún rectángulo de agua.
    // [POO · Herencia] El rectángulo, la lista y el dibujo en el editor vienen de WorldArea.
    public class WaterZone : WorldArea<WaterZone>
    {
        protected override Color GizmoColor => new Color(0.3f, 0.55f, 0.9f, 0.35f);
        protected override bool FilledGizmo => true;

        public static new bool Contains(Vector2 point)
        {
            foreach (WaterZone z in All)
                if (z.area.Contains(point)) return true;
            return false;
        }
    }
}
