using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChoiceManager : MonoBehaviour
{
    public GameObject choiceButtonPrefab;
    public Transform buttonContainer;
    public Dictionary<string, Action> Choices = new Dictionary<string, Action>();

    public event Action OnChoiceMade;

    public void Start()
    {
        gameObject.SetActive(false);
    }

    // Method to generate choices
    public void GenerateChoices()
    {
        // Clear existing buttons
        foreach (Transform child in buttonContainer)
        {
            Destroy(child.gameObject);
        }

        // Create a button for each choice in the dictionary
        foreach (var choice in Choices)
        {
            GameObject buttonGO = Instantiate(choiceButtonPrefab, buttonContainer);
            Button button = buttonGO.GetComponent<Button>();
            TextMeshProUGUI buttonText = buttonGO.GetComponentInChildren<TextMeshProUGUI>();

            if (buttonText != null)
            {
                buttonText.text = choice.Key;
            }

            if (button != null)
            {
                Action action = choice.Value;
                button.onClick.AddListener(() => {
                    OnChoiceMade?.Invoke();
                    action?.Invoke();
                });
            }
        }
    }
}
