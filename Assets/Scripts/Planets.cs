using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Planets : MonoBehaviour
{

	private Vector3 planetPos;
	private ScrollingTexture quad;
	private PlayerController player;
	private QuickSpawner spawner;
	private bool saved;

	void Start()
	{
		quad = GameObject.Find("Quad").GetComponent<ScrollingTexture>();
		player = GameObject.Find("Player").GetComponent<PlayerController>();
		spawner = GameObject.Find("Planets").GetComponent<QuickSpawner>();
	}
	
	// Update is called once per frame
	void Update () {
		
		planetPos = this.transform.position;
		
		planetPos.x -= (Mathf.Sqrt(quad.materialOffset.x) * 2f) * Time.deltaTime;

		this.transform.position = planetPos;

	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		// A planet has two colliders, so the ship can touch it twice at once
		if (saved || !other.CompareTag("Player"))
		{
			return;
		}

		saved = true;
		int randomSecs = Random.Range(0, 10);
		
		player.planets += 1;
		Destroy(this.gameObject);
		spawner.secondsBetweenSpawnWaves = randomSecs;

	}
}
