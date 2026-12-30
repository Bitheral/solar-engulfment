using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour {

	void Start()
	{
		Time.timeScale = 1;
#if UNITY_WEBGL
		GameObject.Find("Exit").SetActive(false); // "Press Esc to quit game"
#endif
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Return))
		{
			SceneManager.LoadScene("Game");
		}
#if !UNITY_WEBGL
		// Quitting in a browser would leave a dead canvas on the page
		else if (Input.GetKeyDown(KeyCode.Escape))
		{
			Application.Quit();
		}
#endif
	}
} 
