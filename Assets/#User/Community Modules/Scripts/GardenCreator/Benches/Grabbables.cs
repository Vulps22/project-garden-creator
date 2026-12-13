using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>Turns a model into something Somnium's hands pick up: layer, collider, kinematic body and grab.</summary>
    public static class Grabbables
    {
        private const int PhysicalObjectLayer = 7;
        private const int GrabbableInteractionLayer = 1 << 3;

        /// <summary>Makes an inactive model grabbable, moved and turned by the hand; held by two hands when twoHands, and then scaled when twoHandedScaling.</summary>
        public static XRGrabInteractable Make(GameObject model, bool twoHands, bool twoHandedScaling)
        {
            SetLayer(model.transform, PhysicalObjectLayer);
            if (model.GetComponentInChildren<Collider>(true) == null)
            {
                Bounds bounds = LocalBounds(model);
                BoxCollider box = model.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
            }

            Rigidbody body = model.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            XRGeneralGrabTransformer transformer = model.AddComponent<XRGeneralGrabTransformer>();
            transformer.allowTwoHandedScaling = twoHandedScaling;

            XRGrabInteractable grab = model.AddComponent<XRGrabInteractable>();
            grab.interactionLayers = GrabbableInteractionLayer;
            grab.selectMode = twoHands ? InteractableSelectMode.Multiple : InteractableSelectMode.Single;
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.retainTransformParent = true;
            grab.colliders.AddRange(model.GetComponentsInChildren<Collider>(true));
            BodyPassThrough.Apply(model);
            return grab;
        }

        /// <summary>The model's mesh bounds in its own space.</summary>
        public static Bounds LocalBounds(GameObject model)
        {
            Bounds bounds = default;
            bool any = false;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                Bounds mesh = filter.sharedMesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = mesh.center + Vector3.Scale(mesh.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    Vector3 local = model.transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (any) bounds.Encapsulate(local);
                    else bounds = new Bounds(local, Vector3.zero);
                    any = true;
                }
            }
            return bounds;
        }

        /// <summary>The model's mesh and collider points in space's coordinates: a mesh's vertices when it can be read, else its bounds' corners.</summary>
        public static Vector3[] Points(GameObject model, Transform space)
        {
            HashSet<Vector3> points = new HashSet<Vector3>();
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true)) AddMesh(filter.sharedMesh, filter.transform, space, points);
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
            {
                if (collider is MeshCollider meshCollider) AddMesh(meshCollider.sharedMesh, collider.transform, space, points);
                else if (collider is BoxCollider box) AddBox(new Bounds(box.center, box.size), collider.transform, space, points);
            }
            Vector3[] result = new Vector3[points.Count];
            points.CopyTo(result);
            return result;
        }

        private static void AddMesh(Mesh mesh, Transform from, Transform space, HashSet<Vector3> points)
        {
            if (mesh == null) return;
            if (!mesh.isReadable)
            {
                AddBox(mesh.bounds, from, space, points);
                return;
            }
            Matrix4x4 toSpace = space.worldToLocalMatrix * from.localToWorldMatrix;
            foreach (Vector3 vertex in mesh.vertices) points.Add(toSpace.MultiplyPoint3x4(vertex));
        }

        private static void AddBox(Bounds bounds, Transform from, Transform space, HashSet<Vector3> points)
        {
            Matrix4x4 toSpace = space.worldToLocalMatrix * from.localToWorldMatrix;
            for (int c = 0; c < 8; c++)
                points.Add(toSpace.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1))));
        }

        private static void SetLayer(Transform item, int layer)
        {
            item.gameObject.layer = layer;
            foreach (Transform child in item) SetLayer(child, layer);
        }
    }
}
