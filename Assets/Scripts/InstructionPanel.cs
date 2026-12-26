
using UnityEngine;

public class InstructionPanelController : MonoBehaviour
{
    public GameObject instructionPanel;

    public void ShowInstructions()
    {
        instructionPanel.SetActive(true);
    }

    public void HideInstructions()
    {
        instructionPanel.SetActive(false);
    }
   

}
