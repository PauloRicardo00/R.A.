using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace CardapioRA
{
    public sealed class ARAnchoredObjectSpawner : MonoBehaviour
    {
        [SerializeField] ARAnchorManager m_AnchorManager;
        [SerializeField] ObjectSpawner m_ObjectSpawner;
        [SerializeField] XRRayInteractor m_ARInteractor;

        readonly List<ARAnchor> m_Anchors = new();

        public void SpawnAtSurface(Vector3 hitPosition, Vector3 hitNormal)
        {
            if (!m_AnchorManager || !m_AnchorManager.isActiveAndEnabled ||
                m_AnchorManager.subsystem?.running != true || !m_ARInteractor ||
                !m_ARInteractor.TryGetCurrentARRaycastHit(out var hit) ||
                hit.trackable is not ARPlane plane || !plane ||
                plane.trackingState != TrackingState.Tracking ||
                plane.alignment != PlaneAlignment.HorizontalUp ||
                (hit.hitType & TrackableType.PlaneWithinPolygon) == 0)
                return;

            var anchor = m_AnchorManager.AttachAnchor(plane, new Pose(hitPosition, Quaternion.identity));
            if (!anchor)
                return;

            GameObject placed = null;
            Action<GameObject> capture = instance => placed = instance;
            m_ObjectSpawner.objectSpawned += capture;
            try
            {
                m_ObjectSpawner.TrySpawnObject(hitPosition, hitNormal);
            }
            finally
            {
                m_ObjectSpawner.objectSpawned -= capture;
                if (!placed)
                    Destroy(anchor.gameObject);
            }

            if (!placed)
                return;

            // Keep the object selectable for deletion while disabling movement by gestures.
            foreach (var grab in placed.GetComponentsInChildren<XRGrabInteractable>())
            {
                grab.trackPosition = false;
                grab.trackRotation = false;
                grab.trackScale = false;
                grab.throwOnDetach = false;
            }

            placed.transform.SetParent(anchor.transform, true);
            m_Anchors.Add(anchor);
        }

        void Update()
        {
            for (int i = m_Anchors.Count - 1; i >= 0; i--)
            {
                var anchor = m_Anchors[i];
                if (anchor && anchor.transform.childCount > 0)
                    continue;
                if (anchor)
                    Destroy(anchor.gameObject);
                m_Anchors.RemoveAt(i);
            }
        }
    }
}