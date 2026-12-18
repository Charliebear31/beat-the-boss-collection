using System.Collections;
using UnityEngine;

public class ToyRobotWeaponScript : WeaponScript
{
	public Transform backAnchor;

	public float[] betweenDrops;

	private bool backAnimating;

	private Vector3 backClosed;

	public Transform frontFootAnchor;

	public Transform backFootAnchor;

	private Vector3 footYMove;

	private Vector3 footXMove;

	public Transform armAnchor;

	public float stepAmount;

	public int minSteps;

	public int maxSteps;

	private int totalSteps;

	private float lastPostionX;

	private int currentStep;

	private bool dirLeft;

	public Transform bombStart;

	public GameObject bombPrefab;

	public GameObject laserPrefab;

	public Transform laserStart;

	public float laserSpeed;

	public Transform faceAnchor;

	public Transform bodyAnchor;

	public tk2dSprite[] lights;

	public AudioClip popOut;

	protected override void Start()
	{
		base.Start();
		base.transform.rotation = Quaternion.identity;
		backClosed = new Vector3(0f, 0f, 90f);
		footXMove = new Vector3(0.1f, 0f, 0f);
		footYMove = new Vector3(0f, 0.03f, 0f);
		lastPostionX = base.transform.position.x;
		currentStep = 0;
		totalSteps = Random.Range(minSteps, maxSteps);
		dirLeft = true;
		StartCoroutine(MoveEnum());
		StartCoroutine(BackEnum());
		StartCoroutine(ShootEnum());
		StartCoroutine(Shake(faceAnchor));
		StartCoroutine(Shake(bodyAnchor));
		StartCoroutine(Shake(armAnchor));
		StartCoroutine(FlashLights());
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
	}

	private IEnumerator BackEnum()
	{
		while (true)
		{
			if ((bool)backAnchor)
			{
				Quaternion rot = backAnchor.rotation;
				bool flipBack2 = false;
				if (!dirLeft)
				{
					Vector3 localScale = backAnchor.localScale;
					localScale.x *= -1f;
					backAnchor.localScale = localScale;
					flipBack2 = true;
				}
				rot.eulerAngles = Vector3.zero;
				backAnchor.rotation = rot;
				if (flipBack2)
				{
					Vector3 localScale2 = backAnchor.localScale;
					localScale2.x *= -1f;
					backAnchor.localScale = localScale2;
				}
				yield return new WaitForSeconds(0.25f);
				DropBomb();
				yield return new WaitForSeconds(0.25f);
				flipBack2 = false;
				if (!dirLeft)
				{
					Vector3 localScale3 = backAnchor.localScale;
					localScale3.x *= -1f;
					backAnchor.localScale = localScale3;
					flipBack2 = true;
				}
				rot.eulerAngles = backClosed;
				backAnchor.rotation = rot;
				if (flipBack2)
				{
					Vector3 localScale4 = backAnchor.localScale;
					localScale4.x *= -1f;
					backAnchor.localScale = localScale4;
				}
				yield return new WaitForSeconds(betweenDrops[base.weaponLevelInInt] - 0.5f);
			}
		}
	}

	private void DropBomb()
	{
		GameObject gameObject = Object.Instantiate(bombPrefab);
		Vector3 position = bombStart.position;
		gameObject.transform.position = position;
		float y = 1.5f;
		float num = 1f;
		if (!dirLeft)
		{
			num *= -1f;
		}
		gameObject.GetComponent<Rigidbody>().AddForce(new Vector3(num, y, 0f), ForceMode.Impulse);
		SoundManager.instance.PlaySound(popOut);
	}

	private IEnumerator MoveEnum()
	{
		while (true)
		{
			if ((bool)frontFootAnchor && (bool)backFootAnchor)
			{
				GHTool.MoveBy(backFootAnchor.gameObject, footYMove, 0.5f);
				yield return new WaitForSeconds(0.6f);
				GHTool.MoveBy(backFootAnchor.gameObject, -footXMove, 0.5f);
				GHTool.MoveBy(frontFootAnchor.gameObject, footXMove, 0.5f);
				yield return new WaitForSeconds(0.2f);
				PushToy();
				yield return new WaitForSeconds(0.4f);
				GHTool.MoveBy(backFootAnchor.gameObject, -footYMove, 0.5f);
				yield return new WaitForSeconds(0.6f);
				GHTool.MoveBy(frontFootAnchor.gameObject, footYMove, 0.5f);
				yield return new WaitForSeconds(0.6f);
				GHTool.MoveBy(backFootAnchor.gameObject, footXMove, 0.5f);
				GHTool.MoveBy(frontFootAnchor.gameObject, -footXMove, 0.5f);
				yield return new WaitForSeconds(0.2f);
				PushToy();
				yield return new WaitForSeconds(0.4f);
				GHTool.MoveBy(frontFootAnchor.gameObject, -footYMove, 0.5f);
				yield return new WaitForSeconds(0.6f);
			}
		}
	}

	private void PushToy()
	{
		if ((double)Mathf.Abs(lastPostionX - base.transform.position.x) < 0.001)
		{
			currentStep = totalSteps;
		}
		lastPostionX = base.transform.position.x;
		if (currentStep >= totalSteps)
		{
			SwitchDirection();
			currentStep = 0;
			totalSteps = Random.Range(minSteps, maxSteps);
		}
		float num = stepAmount;
		if (dirLeft)
		{
			num *= -1f;
		}
		base.transform.GetComponent<Rigidbody>().velocity = new Vector3(num, 0f, 0f);
		currentStep++;
	}

	private void SwitchDirection()
	{
		Vector3 localScale = base.transform.localScale;
		localScale.x *= -1f;
		base.transform.localScale = localScale;
		dirLeft = !dirLeft;
	}

	private IEnumerator ShootEnum()
	{
		while (true)
		{
			yield return new WaitForSeconds(betweenDrops[base.weaponLevelInInt] / 2f);
			Shoot();
		}
	}

	private void Shoot()
	{
		GameObject gameObject = Object.Instantiate(laserPrefab);
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		component.InitWeaponScript(laserStart.position, base.weaponLevelInInt);
		gameObject.transform.rotation = Quaternion.identity;
		Vector3 velocity = Vector3.right * laserSpeed;
		if (dirLeft)
		{
			velocity *= -1f;
		}
		gameObject.GetComponent<Rigidbody>().velocity = velocity;
	}

	private IEnumerator Shake(Transform iTran)
	{
		float twitchDur = 0.1f;
		Vector3 origin = iTran.localPosition;
		while (true)
		{
			Vector3 next = origin;
			next.y += Random.Range(-0.01f, 0.01f);
			next.x += Random.Range(-0.01f, 0.01f);
			iTran.localPosition = next;
			yield return new WaitForSeconds(twitchDur);
			iTran.localPosition = origin;
			yield return new WaitForSeconds(twitchDur);
		}
	}

	private IEnumerator FlashLights()
	{
		while (true)
		{
			tk2dSprite[] array = lights;
			foreach (tk2dSprite tk2dSprite2 in array)
			{
				float value = Random.value;
				tk2dSprite2.gameObject.SetActive(value > 0.5f);
			}
			yield return new WaitForSeconds(0.3f);
		}
	}
}
