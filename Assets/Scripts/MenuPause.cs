using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuPause : MonoBehaviour
{
    [SerializeField] private GameObject pauseButton; // Reference to the pause buttons UI
    [SerializeField] private GameObject pauseMenu;   // Reference to the pause menu UI
    public void PauseGame()
    {
        Time.timeScale = 0f;
        pauseButton.SetActive(false);  // Additional logic to show pause menu UI can be added here
        pauseMenu.SetActive(true);
    }
    public void ResumeGame()
    {
        Time.timeScale = 1f;
        pauseButton.SetActive(true);   // Additional logic to hide pause menu UI can be added here
        pauseMenu.SetActive(false);
    }
    public void RestartGame()
{
    Time.timeScale = 1f;
    SceneManager.LoadScene(SceneManager.GetActiveScene().name); // Reload the current scene
    // Logic to restart the game can be added here

}
public void ExitGame()
{
    Time.timeScale = 1f;
    SceneManager.LoadScene("MainMenu"); // Load the main menu scene
    // Logic to quit the game can be added here
}
}
