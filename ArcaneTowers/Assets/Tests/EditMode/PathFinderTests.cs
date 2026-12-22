using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    /// <summary>Перевірка пошуку шляху (A*) на простих уявних перешкодах, без сцени.</summary>
    public class PathFinderTests
    {
        private static readonly Vector2 Start = new Vector2(3f, -4f), Goal = new Vector2(3f, 4f);

        /// <summary>Стіна вздовж y = 0 з проходом ліворуч від x = -2.</summary>
        private static float Wall(Vector2 point) =>
            Mathf.Abs(point.y) < 0.6f && point.x > -2f ? float.PositiveInfinity : 1f;

        [Test]
        public void Path_GoesAroundWall()
        {
            List<Vector2> path = PathFinder.Find(Start, Goal, 0.4f, Wall);

            Assert.LessOrEqual(Vector2.Distance(path[0], Goal), 0.4f, "Шлях має закінчуватися біля цілі");
            Assert.IsTrue(path.All(point => Wall(point) == 1f), "Шлях не має йти крізь стіну");
            Assert.IsTrue(path.Any(point => point.x <= -2f), "Шлях має вести через прохід");
        }

        [Test]
        public void Path_StopsAsSoonAsGoalIsWithinReach()
        {
            List<Vector2> path = PathFinder.Find(Start, Goal, 3f, _ => 1f);

            Assert.LessOrEqual(Vector2.Distance(path[0], Goal), 3f);
            Assert.Greater(Vector2.Distance(path[1], Goal), 3f, "Далі йти не треба: з першої такої точки вже можна бити");
        }

        [Test]
        public void Path_AvoidsCrowd_ButPassesThroughWhenThereIsNoOtherWay()
        {
            // Натовп посередині: обійти трохи довше, але дешевше.
            float Crowd(Vector2 point) => point.magnitude < 1.5f ? 8f : 1f;
            List<Vector2> around = PathFinder.Find(new Vector2(0f, -4f), new Vector2(0f, 4f), 0.4f, Crowd);
            Assert.IsTrue(around.All(point => Crowd(point) == 1f), "Натовп дешевше обійти");

            // Натовп у єдиному проході: ідемо крізь нього.
            float Gap(Vector2 point) => Mathf.Abs(point.y) >= 0.6f ? 1f : Mathf.Abs(point.x) < 1f ? 8f : float.PositiveInfinity;
            List<Vector2> through = PathFinder.Find(new Vector2(0f, -4f), new Vector2(0f, 4f), 0.4f, Gap);
            Assert.LessOrEqual(Vector2.Distance(through[0], new Vector2(0f, 4f)), 0.4f, "Іншого шляху немає — проходимо крізь натовп");
        }

        [Test]
        public void ClosedGoal_PathLeadsToNearestPlace()
        {
            float Closed(Vector2 point) => Mathf.Abs(point.y) < 0.6f ? float.PositiveInfinity : 1f;
            List<Vector2> path = PathFinder.Find(new Vector2(-5f, -4f), Goal, 0.4f, Closed);

            Assert.AreEqual(3f, path[0].x, 0.01f);
            Assert.AreEqual(-1f, path[0].y, 0.01f, "Коли дійти не можна, стаємо найближче до цілі");
        }

        /// <summary>Старт усередині перешкоди (юніта щойно виштовхнули) не має зациклити пошук.</summary>
        [Test]
        public void StartInsideObstacle_FindsWayOut()
        {
            List<Vector2> path = PathFinder.Find(new Vector2(3f, 0.5f), Goal, 0.4f, Wall);
            Assert.LessOrEqual(Vector2.Distance(path[0], Goal), 0.4f);
        }
    }
}
