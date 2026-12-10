using System.Collections.Generic;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Raft;
using UnityEngine;

namespace GasSafari.Hazards
{
    // Volumen que ocupa un jefe de Historia (PV-86): desde los carriles del pulpo, delante del cierre, hasta el cuerpo,
    // detrás del cierre. Sirve para elegir un tramo del cauce sin obstáculos sólidos ni piezas móviles (OverlapBox más
    // el recorrido completo de cada peligro móvil) y, si no hay ninguno, para ocultar durante la pelea lo que lo invade.
    internal static class BossArena
    {
        internal const float Back = 19f;
        internal const float Front = 12f;
        // La caja empieza un poco sobre el agua: el lecho del cauce nunca cuenta.
        internal const float AboveWater = 0.4f;
        internal const float Height = 13f;
        // Más grande que esto es orilla, terreno o una zona: no cuenta como obstáculo.
        private const float BankSize = 45f;
        // La caja queda dentro del cauce: las orillas no cuentan.
        private const float Margin = -1f;

        private static readonly Collider[] Hits = new Collider[128];
        private static readonly List<Renderer> Renderers = new List<Renderer>();
        private static readonly List<Collider> Colliders = new List<Collider>();

        internal static void Box(Vector3 anchor, Quaternion heading, float width, out Vector3 center, out Vector3 half)
        {
            center = anchor + heading * new Vector3(0f, Height * 0.5f + AboveWater, (Front - Back) * 0.5f);
            half = new Vector3(width * 0.5f + Margin, Height * 0.5f, (Front + Back) * 0.5f);
        }

        // Objetos que invaden el volumen del jefe: peligros (con todo su recorrido) y piezas sólidas del escenario.
        // Los ya ocultos (sin renderer ni collider activos) no cuentan.
        internal static int FindIntruders(Vector3 anchor, Quaternion heading, float width, List<GameObject> into)
        {
            into?.Clear();
            Box(anchor, heading, width, out var center, out var half);
            int count = 0;
            int mask = (1 << GameLayers.Environment) | (1 << GameLayers.Hazard);
            int found = Physics.OverlapBoxNonAlloc(center, half, Hits, heading, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < found; i++)
            {
                var collider = Hits[i];
                if (collider == null || !collider.enabled || IsCrewOrRaft(collider) || IsBank(collider.transform))
                    continue;
                var size = collider.bounds.size;
                if (size.x > BankSize || size.z > BankSize)
                    continue;
                var hazard = collider.GetComponentInParent<HazardBase>();
                var owner = hazard != null ? hazard.gameObject : collider.gameObject;
                if (Add(into, owner))
                    count++;
            }
            foreach (var hazard in Object.FindObjectsByType<HazardBase>(FindObjectsSortMode.None))
            {
                if (!hazard.isActiveAndEnabled || (into != null && into.Contains(hazard.gameObject)))
                    continue;
                if (!SweptBounds(hazard, out var bounds) || !Overlaps(bounds, center, half, heading))
                    continue;
                if (Add(into, hazard.gameObject))
                    count++;
            }
            return count;
        }

        private static bool Add(List<GameObject> into, GameObject owner)
        {
            if (into == null)
                return true;
            if (into.Contains(owner))
                return false;
            into.Add(owner);
            return true;
        }

        // Orillas, muros del cauce, suelo y aceras: el borde del canal, no un obstáculo dentro de él.
        private static readonly string[] BankGroups = { "Walls", "Banks", "Ground", "Acera", "Channel", "Water" };

        private static bool IsBank(Transform item)
        {
            for (var t = item; t != null; t = t.parent)
                foreach (var name in BankGroups)
                    if (t.name == name)
                        return true;
            return false;
        }

        private static bool IsCrewOrRaft(Collider collider)
        {
            var body = collider.attachedRigidbody;
            return body != null && (body.GetComponent<RaftController>() != null || body.GetComponent<PlayerAvatar>() != null);
        }

        // Caja de lo que se ve o choca del peligro, estirada por su recorrido. Falso si no tiene nada visible ni sólido
        // (zonas de corriente, viento, oscuridad) o si es tan grande que es una zona.
        private static bool SweptBounds(HazardBase hazard, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            hazard.GetComponentsInChildren(false, Renderers);
            foreach (var renderer in Renderers)
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
                    continue;
                Encapsulate(ref bounds, ref any, renderer.bounds);
            }
            hazard.GetComponentsInChildren(false, Colliders);
            foreach (var collider in Colliders)
            {
                if (collider.enabled && !collider.isTrigger)
                    Encapsulate(ref bounds, ref any, collider.bounds);
            }
            if (!any || bounds.size.x > BankSize || bounds.size.z > BankSize)
                return false;
            hazard.GetReach(out var from, out var to);
            var start = new Bounds(bounds.center + from, bounds.size);
            var end = new Bounds(bounds.center + to, bounds.size);
            bounds.Encapsulate(start);
            bounds.Encapsulate(end);
            return true;
        }

        private static void Encapsulate(ref Bounds bounds, ref bool any, Bounds add)
        {
            if (!any)
            {
                bounds = add;
                any = true;
            }
            else
                bounds.Encapsulate(add);
        }

        // Caja alineada con el mundo contra caja girada en Y (proyección sobre los ejes de la caja girada: conservador).
        internal static bool Overlaps(Bounds bounds, Vector3 center, Vector3 half, Quaternion heading)
        {
            var local = Quaternion.Inverse(heading) * (bounds.center - center);
            var right = heading * Vector3.right;
            var forward = heading * Vector3.forward;
            var e = bounds.extents;
            float rx = Mathf.Abs(right.x) * e.x + Mathf.Abs(right.z) * e.z;
            float rz = Mathf.Abs(forward.x) * e.x + Mathf.Abs(forward.z) * e.z;
            return Mathf.Abs(local.x) <= half.x + rx && Mathf.Abs(local.y) <= half.y + e.y && Mathf.Abs(local.z) <= half.z + rz;
        }

        // Oculta (sin renderer ni collider) lo que invade la arena: peligros y piezas sueltas dentro del cauce (nunca orillas
        // ni muros del canal, que ni siquiera cuentan como invasores). Devuelve lo apagado para devolverlo al terminar.
        internal static void Hide(List<GameObject> intruders, List<Component> hidden)
        {
            foreach (var owner in intruders)
            {
                if (owner == null || IsBank(owner.transform))
                    continue;
                // Un peligro se apaga entero: algunos vuelven a encender sus piezas solos (rejas, globos, cangrejos).
                if (owner.GetComponent<HazardBase>() != null)
                {
                    if (owner.activeSelf)
                    {
                        owner.SetActive(false);
                        hidden.Add(owner.transform);
                    }
                    continue;
                }
                owner.GetComponentsInChildren(false, Renderers);
                foreach (var renderer in Renderers)
                    if (renderer.enabled)
                    {
                        renderer.enabled = false;
                        hidden.Add(renderer);
                    }
                owner.GetComponentsInChildren(false, Colliders);
                foreach (var collider in Colliders)
                    if (collider.enabled)
                    {
                        collider.enabled = false;
                        hidden.Add(collider);
                    }
            }
        }

        internal static void Restore(List<Component> hidden)
        {
            foreach (var component in hidden)
            {
                if (component is Transform owner && owner != null)
                    owner.gameObject.SetActive(true);
                else if (component is Renderer renderer && renderer != null)
                    renderer.enabled = true;
                else if (component is Collider collider && collider != null)
                    collider.enabled = true;
            }
            hidden.Clear();
        }
    }
}
