using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Tools > Bitheral > Retake screenshots. Plays the game, sets up the same five moments as the original screenshots,
/// and saves them in the Screenshots folder, ready to upload in the CMS.
/// </summary>
public static class Screenshots
{
	private const string Folder = "Screenshots";
	private const string Running = "Screenshots.Running";
	private const string Best = "Best";
	private const int Width = 3840, Height = 2160;
	private const float OriginalWidth = 1280, OriginalHeight = 720;

	[MenuItem("Tools/Bitheral/Retake screenshots")]
	private static void Retake()
	{
		if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
		{
			return;
		}

		SessionState.SetBool(Running, true);
		EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
		EditorApplication.EnterPlaymode();
	}

	// Entering play mode reloads the scripts, so this has to pick up from there
	[InitializeOnLoadMethod]
	private static void Listen()
	{
		EditorApplication.playModeStateChanged += state =>
		{
			if (!SessionState.GetBool(Running, false))
			{
				return;
			}

			if (state == PlayModeStateChange.EnteredPlayMode)
			{
				TakeAll();
			}
			else if (state == PlayModeStateChange.EnteredEditMode)
			{
				SessionState.EraseBool(Running);
				EditorSceneManager.playModeStartScene = null;
			}
		};
	}

	private static async void TakeAll()
	{
		// Losing on purpose mustn't change the real best score
		bool hadBest = PlayerPrefs.HasKey(Best);
		int best = PlayerPrefs.GetInt(Best);

		try
		{
			PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
			PlayModeWindow.SetCustomRenderingResolution(Width, Height, "Screenshots");
			Directory.CreateDirectory(Folder);

			// All positions are in pixels from the top left, as measured on the original screenshots
			await Load("MainMenu");
			await Take(1, new Vector2(692, 394), "FlameBT");

			await Load("Game", 51);
			Spawn("Habitable", 856, 595);
			await Take(2, new Vector2(724, 507), "FlameTB");

			await Load("Game", 51);
			Spawn("powerup_heal", 1015, 361);
			await Take(3, new Vector2(745, 384), "FlameTB");

			await Load("Game", 54);
			PlayerPrefs.SetInt(Best, 0);
			GameObject lost = Spawn("Rocky", 60, 360);
			await Lose(() => lost == null, new Vector2(471, 366));
			Spawn("Gas", 632, 360);
			Spawn("powerup_heal", 875, 359);
			await Take(4, new Vector2(471, 366), "FlameTB");

			await Load("Game", 10);
			PlayerPrefs.SetInt(Best, 0);
			Player.health = 1;
			await Lose(() => Player.health <= 0, new Vector2(382, 457));
			Spawn("powerup_heal", 629, 123);
			await Take(5, new Vector2(382, 457), null);

			Debug.Log("Screenshots saved in " + Path.GetFullPath(Folder));
			EditorUtility.RevealInFinder(Folder + "/solar-engulfment-1.png");
		}
		catch (Exception e)
		{
			Debug.LogException(e);
		}
		finally
		{
			if (hadBest)
			{
				PlayerPrefs.SetInt(Best, best);
			}
			else
			{
				PlayerPrefs.DeleteKey(Best);
			}

			PlayerPrefs.Save();
			EditorApplication.ExitPlaymode();
		}
	}

	private static PlayerController Player => Object.FindFirstObjectByType<PlayerController>();

	private static async Awaitable Load(string scene, int planets = 0)
	{
		await SceneManager.LoadSceneAsync(scene);
		await Awaitable.NextFrameAsync();
		Time.timeScale = 0;
		Player.planets = planets;

		foreach (QuickSpawner spawner in Object.FindObjectsByType<QuickSpawner>(FindObjectsSortMode.None))
		{
			spawner.isActive = false;
		}
	}

	private static GameObject Spawn(string prefab, float x, float y)
	{
		return Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{prefab}.prefab"), World(x, y), Quaternion.identity);
	}

	private static Vector3 World(float x, float y)
	{
		Camera camera = Camera.main;
		Vector3 world = camera.ViewportToWorldPoint(new Vector3(x / OriginalWidth, 1 - y / OriginalHeight, -camera.transform.position.z));
		world.z = 0;
		return world;
	}

	// Lets the game run until it ends by itself, with the ship held in place
	private static async Awaitable Lose(Func<bool> lost, Vector2 ship)
	{
		Time.timeScale = 1;

		for (int frame = 0; !lost(); frame++)
		{
			if (frame > 1000)
			{
				throw new TimeoutException("The game didn't end.");
			}

			Player.transform.position = World(ship.x, ship.y);
			await Awaitable.NextFrameAsync();
		}

		Time.timeScale = 0;
	}

	private static async Awaitable Take(int number, Vector2 ship, string flame)
	{
		PlayerController player = Player;
		player.transform.position = World(ship.x, ship.y);

		// The labels need a few frames to settle around the ship
		for (int frame = 0; frame < 5; frame++)
		{
			await Awaitable.NextFrameAsync();
		}

		// Without keys held down, the ship would turn its flames off again
		player.enabled = false;

		if (flame != null)
		{
			player.GetComponentsInChildren<SpriteRenderer>(true).First(part => part.name == flame).enabled = true;
		}

		await Awaitable.NextFrameAsync();
		await Awaitable.EndOfFrameAsync();

		Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();

		if (shot.width != Width || shot.height != Height)
		{
			throw new InvalidOperationException($"The Game view is {shot.width}x{shot.height} instead of {Width}x{Height}.");
		}

		File.WriteAllBytes($"{Folder}/solar-engulfment-{number}.png", shot.EncodeToPNG());
		Object.Destroy(shot);
	}
}
