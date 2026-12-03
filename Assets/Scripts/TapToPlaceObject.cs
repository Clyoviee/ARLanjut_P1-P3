
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Memastikan ARRaycastManager terpasang pada objek ini
[RequireComponent(typeof(ARRaycastManager))]
public class TapToPlaceObject : MonoBehaviour
{
    [Header("Pengaturan Objek Virtual")]
    [Tooltip("Prefab objek 3D yang akan diletakkan di dunia nyata")]
    public GameObject objectToPlace;

    private ARRaycastManager _arRaycastManager;
    private GameObject _spawnedObject;

    private static List<ARRaycastHit> _hits =
        new List<ARRaycastHit>();

    void Awake()
    {
        // Mengambil komponen ARRaycastManager
        _arRaycastManager = GetComponent<ARRaycastManager>();
    }

    void Update()
    {
        // Memeriksa apakah ada sentuhan di layar
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);

        // Hanya bekerja saat pertama kali layar disentuh
        if (touch.phase == TouchPhase.Began)
        {
            // Melakukan Raycast ke bidang fisik
            if (_arRaycastManager.Raycast(
                touch.position,
                _hits,
                TrackableType.PlaneWithinPolygon))
            {
                // Mengambil posisi dan rotasi titik sentuhan
                Pose hitPose = _hits[0].pose;

                if (_spawnedObject == null)
                {
                    // Membuat objek baru
                    _spawnedObject = Instantiate(
                        objectToPlace,
                        hitPose.position,
                        hitPose.rotation
                    );

                    Debug.Log(
                        "Objek AR berhasil diletakkan pada posisi: "
                        + hitPose.position
                    );
                }
                else
                {
                    // Memindahkan objek yang sudah ada
                    _spawnedObject.transform.position =
                        hitPose.position;

                    _spawnedObject.transform.rotation =
                        hitPose.rotation;

                    Debug.Log(
                        "Posisi objek AR diperbarui ke: "
                        + hitPose.position
                    );
                }
            }
        }
    }
}
