using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageTargetSpawner : MonoBehaviour
{
    public ARTrackedImageManager trackedImageManager;
    public GameObject spawnPrefab;

    public Vector3 localPositionOffset = new Vector3(0f, 0.05f, 0f);
    public Vector3 localRotationOffset = Vector3.zero;
    public Vector3 localScale = new Vector3(1f, 1f, 1f);

    private Dictionary<string, GameObject> spawnedObjects = new Dictionary<string, GameObject>();

    private void OnEnable()
    {
        trackedImageManager.trackedImagesChanged += OnTrackedImagesChanged;
    }

    private void OnDisable()
    {
        trackedImageManager.trackedImagesChanged -= OnTrackedImagesChanged;
    }

    private void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs args)
    {
        foreach (ARTrackedImage image in args.added)
        {
            UpdateImage(image);
        }

        foreach (ARTrackedImage image in args.updated)
        {
            UpdateImage(image);
        }

        foreach (ARTrackedImage image in args.removed)
        {
            string imageName = image.referenceImage.name;

            if (spawnedObjects.ContainsKey(imageName))
            {
                spawnedObjects[imageName].SetActive(false);
            }
        }
    }

    private void UpdateImage(ARTrackedImage trackedImage)
    {
        string imageName = trackedImage.referenceImage.name;

        if (!spawnedObjects.ContainsKey(imageName))
        {
            GameObject obj = Instantiate(spawnPrefab, trackedImage.transform);
            obj.name = "AR_Object_" + imageName;

            obj.transform.localPosition = localPositionOffset;
            obj.transform.localRotation = Quaternion.Euler(localRotationOffset);
            obj.transform.localScale = localScale;

            spawnedObjects.Add(imageName, obj);
        }

        GameObject spawnedObject = spawnedObjects[imageName];

        if (trackedImage.trackingState == TrackingState.Tracking)
        {
            spawnedObject.SetActive(true);
        }
        else
        {
            spawnedObject.SetActive(false);
        }
    }
}