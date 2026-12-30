using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{

	private float speed;
	private float regen;

	public int health = 100;
	public int planets;
	public float fuel = 100f;

	private ScrollingTexture quad;
	private SpriteRenderer flameLR,flameRL,flameTB,flameBT;
	public TMP_Text healthText, planetsText;
	public RectTransform hud; // left empty on the main menu ship, which has no HUD
	private Vector3 pos;
	
	// Use this for initialization
	void Start()
	{
		quad = GameObject.Find("Quad").GetComponent<ScrollingTexture>();
		speed = Mathf.Sqrt(quad.speed * Time.deltaTime) * 150;

		// Hidden but not locked: a browser takes the Esc key to unlock it
		Cursor.visible = false;

		flameLR = GameObject.Find("FlameLR").GetComponent<SpriteRenderer>();
		flameRL = GameObject.Find("FlameRL").GetComponent<SpriteRenderer>();
		flameTB = GameObject.Find("FlameTB").GetComponent<SpriteRenderer>();
		flameBT = GameObject.Find("FlameBT").GetComponent<SpriteRenderer>();

		flameLR.enabled = true;
		flameRL.enabled = false;
		flameBT.enabled = false;
		flameTB.enabled = false;
	}

	// Update is called once per frame
	void Update ()
	{
		if (health > 100)
		{
			health = 100;
		}
		
		if(health < 100) {
			regen += 5 * Time.deltaTime;
			health += (int)regen;
			regen -= (int)regen;
		}
		
		controls();
		movements();
		limitPos();

	}

	// After every Update, because ScrollingTexture moves the ship as well
	void LateUpdate()
	{
		if (hud == null)
		{
			return;
		}

		healthText.text = "Health: " + health + "%";
		planetsText.text = "Colonies saved: " + planets;
		hud.position = (Vector2)Camera.main.WorldToScreenPoint(this.transform.position);

		// Stop the labels at the screen edges while the ship carries on
		float margin = 20f * hud.lossyScale.x;
		Vector2 min = Vector2.Min(textCorner(healthText, healthText.textBounds.min), textCorner(planetsText, planetsText.textBounds.min));
		Vector2 max = Vector2.Max(textCorner(healthText, healthText.textBounds.max), textCorner(planetsText, planetsText.textBounds.max));
		Vector2 shift = Vector2.zero;
		shift.x = Mathf.Max(0, margin - min.x) - Mathf.Max(0, max.x + margin - Screen.width);
		if (max.y + margin > Screen.height)
		{
			// No room above the ship, so go below it
			shift.y = Camera.main.WorldToScreenPoint(GetComponent<SpriteRenderer>().bounds.min).y - margin - max.y;
		}
		hud.position += (Vector3)shift;
	}

	Vector2 textCorner(TMP_Text text, Vector3 corner)
	{
		return text.transform.TransformPoint(corner);
	}

	void limitPos()
	{
		pos = this.transform.position;

		// The view's width depends on the screen shape; its height never changes
		float maxX = Camera.main.orthographicSize * Camera.main.aspect - GetComponent<SpriteRenderer>().bounds.extents.x;
		pos.x = Mathf.Clamp(pos.x, -maxX, maxX);

		if (pos.y > 4.11)
		{
			pos.y = 4.11f;
		} else if (pos.y < -4.64)
		{
			pos.y = -4.64f;
		}

		this.transform.position = pos;
	}

	void controls()
	{
		// Clamped so that diagonals aren't faster
		Vector2 input = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));

		transform.Translate(Vector2.ClampMagnitude(input, 1) * speed * Time.deltaTime);
	}

	void movements()
	{
		flameRL.enabled = Input.GetAxis("Horizontal") < 0;
		flameBT.enabled = Input.GetAxis("Vertical") > 0;
		flameTB.enabled = Input.GetAxis("Vertical") < 0;
	}
}
