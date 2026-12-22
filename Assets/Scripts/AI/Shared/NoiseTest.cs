using UnityEngine;
using UnityEngine.InputSystem;

public class NoiseTest : MonoBehaviour
{
    [SerializeField] private float noiseRadius = 25f;

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.nKey.wasPressedThisFrame)
        {
            NoiseSystem.MakeNoise(transform.position, noiseRadius);

            Debug.Log("Test sesi oluşturuldu!");
        }
    }
}