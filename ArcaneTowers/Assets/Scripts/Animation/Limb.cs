using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Кінцівка з двох кісток (стегно + гомілка або плече + передпліччя). Знаючи, де має бути ступня чи кисть,
    /// рахує, як зігнути коліно або лікоть (обернена кінематика, IK). Кістка в спокої спрямована вниз (−Y),
    /// «вперед» — це Z.
    /// </summary>
    public static class Limb
    {
        /// <summary>
        /// upper, lower — кістки; target — куди дотягнутися (у світі); bend — у який бік згинається коліно (у світі).
        /// </summary>
        public static void Solve(Transform upper, Transform lower, float upperLength, float lowerLength, Vector3 target, Vector3 bend)
        {
            Vector3 origin = upper.position;
            float scale = upper.lossyScale.y;
            float a = upperLength * scale, b = lowerLength * scale;

            Vector3 toTarget = target - origin;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(a - b) + 0.001f, (a + b) * 0.999f);
            // Якщо ціль точно в суглобі або точно вздовж згину, напрямок не визначений — лишаємо той, що був у минулому кадрі.
            Vector3 direction = toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : -upper.up;

            // Вісь коліна — перпендикуляр до ноги й напрямку згину.
            Vector3 hinge = Vector3.Cross(-direction, bend).normalized;
            if (hinge == Vector3.zero) hinge = upper.right;
            Vector3 side = Vector3.Cross(hinge, -direction); // куди «випинається» коліно

            // Теорема косинусів: сторони трикутника — дві кістки й відстань до цілі.
            float cos = Mathf.Clamp((a * a + distance * distance - b * b) / (2f * a * distance), -1f, 1f);
            float sin = Mathf.Sqrt(1f - cos * cos);
            Vector3 knee = origin + direction * (a * cos) + side * (a * sin);
            Vector3 end = origin + direction * distance;

            Orient(upper, knee - origin, hinge);
            Orient(lower, end - knee, hinge);
        }

        /// <summary>Повертає кістку так, щоб її −Y дивився вздовж direction, а X збігався з віссю шарніра.</summary>
        private static void Orient(Transform bone, Vector3 direction, Vector3 hinge)
        {
            Vector3 up = -direction.normalized;
            bone.rotation = Quaternion.LookRotation(Vector3.Cross(hinge, up), up);
        }
    }
}
