using System.Collections.Generic;
using UnityEngine;

namespace EntreDosMons
{
    // [POO · Abstracción + Herencia] Base de las zonas rectangulares sin físicas (agua, cuerdas y escaleras).
    // Guarda el rectángulo y dibuja su contorno en el editor; cada subclase pone su color y su lista.
    // [POO · Genéricos] T es la propia subclase, así cada tipo de zona tiene su propia lista estática
    // (WaterZone.All solo tiene agua y Climbable.All solo cuerdas y escaleras).
    public abstract class WorldArea<T> : MonoBehaviour where T : WorldArea<T>
    {
        static readonly List<T> all = new List<T>();
        protected static IReadOnlyList<T> All => all;

        [Tooltip("Rectángulo en coordenadas del mundo.")]
        [SerializeField] protected Rect area;

        public Rect Area { get => area; set => area = value; }
        public bool Contains(Vector2 point) => area.Contains(point);

        protected virtual void OnEnable() => all.Add((T)this);
        protected virtual void OnDisable() => all.Remove((T)this);

        // [POO · Polimorfismo] Cada zona elige su color para el editor.
        protected abstract Color GizmoColor { get; }
        protected virtual bool FilledGizmo => false;

        void OnDrawGizmos()
        {
            Gizmos.color = GizmoColor;
            if (FilledGizmo) Gizmos.DrawCube(area.center, area.size);
            else Gizmos.DrawWireCube(area.center, area.size);
        }
    }
}
