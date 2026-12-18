using System.Collections;
using UnityEngine;

public class PostItWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.4f, 0.35f, 0.3f };

	public float DESTROY_TIME_ON_BOSS = 10f;

	public SpriteText postItText;

	public bool postOnAnyObjects = true;

	private bool isGluedOnObject;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		setRandomText();
		GHUtility.PlaySound(Sound.soundImpact9);
	}

	public void GlueOnObject(GameObject attachToObject)
	{
		MonoBehaviour.print("AttachObj:" + attachToObject);
		if (!(attachToObject == null) && (postOnAnyObjects || attachToObject.tag == "BodyPart"))
		{
			if (attachToObject.tag == "BodyPart")
			{
				StartCoroutine(SendBossDamageSoon(attachToObject));
			}
			isGluedOnObject = true;
			base.transform.parent = attachToObject.transform;
			Vector3 localPosition = base.transform.localPosition;
			localPosition.z = -0.2f;
			base.transform.localPosition = localPosition;
			StopCoroutine("AutoDestroyWeapon");
			StartCoroutine("AutoDestroyWeapon", DESTROY_TIME_ON_BOSS);
		}
	}

	private IEnumerator SendBossDamageSoon(GameObject bodyPart)
	{
		yield return new WaitForSeconds(0.0001f);
		SendBossDamage(bodyPart.GetComponent<BodyPart>());
	}

	public bool IsGluedOnObject()
	{
		return isGluedOnObject;
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}

	private void setRandomText()
	{
		string[] array = new string[16]
		{
			"Stupid.", "Kick me", "Fart", "Dumb", "Failure", "Fat", "Artard", "Dork", "Bald", "Go to hell",
			"Slow", "Turtle", "I want mommy", "&@#$ You", "@$$", "..."
		};
		int max = array.Length;
		if (currentLevel == 0)
		{
			max = 5;
		}
		else if (currentLevel == 1)
		{
			max = 10;
		}
		int num = Random.Range(0, max);
		postItText.Text = array[num];
	}
}
