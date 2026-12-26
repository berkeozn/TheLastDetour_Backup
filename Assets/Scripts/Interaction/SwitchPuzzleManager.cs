using UnityEngine;
using System;

public class SwitchPuzzleManager : MonoBehaviour
{
    public enum SwitchType
    {
        Sun,
        Moon,
        Star,
        Tree,
        House
    }

    [Header("Puzzle Settings")]
    [SerializeField] private SwitchType[] correctOrder =
    {
        SwitchType.Sun,
        SwitchType.Moon,
        SwitchType.Star
    };

    [Header("Puzzle Status")]
    [SerializeField] private int currentStep = 0;
    [SerializeField] private bool puzzleCompleted = false;

    public event Action OnPuzzleReset;
    public event Action OnPuzzleCompleted;
    public event Action OnBlackout;
    public event Action OnDanger;

    public bool IsCompleted => puzzleCompleted;

    public void ActivateSwitch(SwitchType type)
    {
        if (puzzleCompleted)
            return;

        switch (type)
        {
            case SwitchType.Tree:
                Debug.Log("Sahte şalter! Elektrikler kesildi!");
                OnBlackout?.Invoke();
                ResetPuzzle();
                return;

            case SwitchType.House:
                Debug.Log("Sahte şalter! Tehlike başladı!");
                OnDanger?.Invoke();
                ResetPuzzle();
                return;
        }

        if (correctOrder == null || correctOrder.Length == 0)
        {
            Debug.LogWarning("Şalter sırası tanımlanmamış!");
            return;
        }

        if (type == correctOrder[currentStep])
        {
            currentStep++;

            Debug.Log(
                "Doğru şalter! İlerleme: " +
                currentStep + "/" + correctOrder.Length
            );

            if (currentStep >= correctOrder.Length)
            {
                CompletePuzzle();
            }
        }
        else
        {
            Debug.Log("Yanlış şalter sırası!");
            ResetPuzzle();
        }
    }

    private void ResetPuzzle()
    {
        currentStep = 0;

        OnPuzzleReset?.Invoke();

        Debug.Log("Şalterler sıfırlandı!");
    }

    private void CompletePuzzle()
    {
        puzzleCompleted = true;

        OnPuzzleCompleted?.Invoke();

        Debug.Log("Bulmaca tamamlandı!");
    }
    [ContextMenu("TEST - Bulmacayı Tamamla")]
    private void TestCompletePuzzle()
{
    if (!Application.isPlaying || puzzleCompleted)
        return;

    CompletePuzzle();
}
public void LoadPuzzle(bool completed)
{
    puzzleCompleted = completed;

    currentStep = completed ? correctOrder.Length : 0;
}
}