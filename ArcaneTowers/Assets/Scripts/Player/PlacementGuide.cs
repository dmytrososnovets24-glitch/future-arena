using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Підказка, куди впаде вибрана карта: підсвічена своя половина поля, коло під курсором і голограма юніта.
    /// Коло стає червоним, коли сюди не можна або не вистачає енергії.
    /// </summary>
    public class PlacementGuide : MonoBehaviour
    {
        [SerializeField] private MeshRenderer zone;
        [SerializeField] private MeshRenderer cursor;
        [SerializeField] private Material hologram;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly Color Valid = new Color(0.30f, 0.95f, 1f), Invalid = new Color(1f, 0.25f, 0.20f);

        private MaterialPropertyBlock block;
        private Transform ghost;
        private UnitData ghostUnit;
        private Vector2 point;
        private float zoneAlpha;
        private float turn;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            cursor.gameObject.SetActive(false);
            zone.enabled = false;
        }

        /// <summary>Показати карту в точці поля. Викликається щокадру, поки карту вибрано.</summary>
        public void Show(CardData card, Vector2 where, bool valid)
        {
            // Коло трохи наздоганяє курсор — рух виглядає м'яким.
            bool first = !cursor.gameObject.activeSelf;
            point = first ? where : Vector2.Lerp(point, where, 1f - Mathf.Exp(-28f * RealTime.Delta));
            cursor.gameObject.SetActive(true);

            float radius = card is SpellCardData spell ? spell.radius : ((UnitCardData)card).unit.bodyRadius + 0.45f;
            turn += RealTime.Delta * 30f;
            cursor.transform.SetPositionAndRotation(Field.Point(point, 0.04f), Quaternion.Euler(0f, 0f, turn));
            cursor.transform.localScale = Vector3.one * (radius * 2f / 0.97f);
            block.SetColor(ColorId, valid ? Valid : Invalid);
            cursor.SetPropertyBlock(block);

            ShowGhost(card is UnitCardData unitCard ? unitCard.unit : null, valid);
            FadeZone(card.IsSpell ? 0f : 1f);
        }

        public void Hide()
        {
            cursor.gameObject.SetActive(false);
            ShowGhost(null, true);
            FadeZone(0f);
        }

        private void FadeZone(float wanted)
        {
            zoneAlpha = Mathf.MoveTowards(zoneAlpha, wanted, RealTime.Delta * 6f);
            zone.enabled = zoneAlpha > 0f;
            if (!zone.enabled) return;
            block.SetFloat(AlphaId, zoneAlpha);
            block.SetColor(ColorId, TeamColors.Get(Team.Player));
            zone.SetPropertyBlock(block);
        }

        /// <summary>Голограма того самого юніта, що з'явиться на полі.</summary>
        private void ShowGhost(UnitData unit, bool valid)
        {
            if (unit != ghostUnit)
            {
                if (ghost != null) Destroy(ghost.gameObject);
                ghost = null;
                ghostUnit = unit;
                if (unit != null)
                {
                    ghost = new GameObject("Ghost").transform;
                    UnitView view = Instantiate(unit.view, ghost);
                    view.Init(Team.Player, Vector2.zero, unit.visualScale, false);
                    view.Tick(Vector2.zero, new ViewInput(), 0.02f);
                    view.enabled = false;
                    foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterial = hologram;
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }
            if (ghost == null) return;
            ghost.position = Field.Point(point);
            block.SetColor(ColorId, (valid ? Valid : Invalid) * 1.4f);
            foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
        }
    }
}
