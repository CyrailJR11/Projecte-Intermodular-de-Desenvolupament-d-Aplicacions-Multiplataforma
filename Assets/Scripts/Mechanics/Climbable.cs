using UnityEngine;

namespace EntreDosMons.Mechanics
{
    public enum ClimbKind { Cuerda, Escalera }

    // Cuerda vertical ('T' + '|') o escalera de madera ('e') por la que se puede trepar con W/S.
    // Quién puede trepar lo decide cada personaje (PlayerCharacter.CanClimb): Nil cuerdas y escaleras, Volt solo escaleras.
    // [POO · Herencia] El rectángulo, la lista y el dibujo en el editor vienen de WorldArea.
    public class Climbable : WorldArea<Climbable>
    {
        [SerializeField] ClimbKind kind;

        public ClimbKind Kind => kind;
        public float CenterX => area.center.x;

        public void Init(ClimbKind climbKind, Rect worldArea)
        {
            kind = climbKind;
            area = worldArea;
        }

        protected override Color GizmoColor =>
            kind == ClimbKind.Cuerda ? new Color(0.9f, 0.7f, 0.3f, 0.6f) : new Color(0.6f, 0.4f, 0.2f, 0.6f);

        public static Climbable Find(Vector2 point, PlayerCharacter who)
        {
            foreach (Climbable c in All)
                if (c.Contains(point) && who.CanClimb(c.Kind)) return c;
            return null;
        }
    }
}
