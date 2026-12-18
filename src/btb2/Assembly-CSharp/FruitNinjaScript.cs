using UnityEngine;

public class FruitNinjaScript : SlashWeaponScript
{
	private float LEVEL_ONE = 100f;

	private float LEVEL_TWO = 110f;

	private float LEVEL_THREE = 120f;

	private float LEVEL_FOUR = 130f;

	public GameObject hitPS;

	public GameObject bloodPS;

	protected BossScript boss;

	protected static int hitCount;

	protected ParticleSystem slashPS;

	protected ComboScript comboText;

	protected LineRenderer lr;

	protected LineRenderer lrInner;

	protected Vector3[] lrLocations;

	protected Vector3[] lrInnerLocations;

	public int lengthOfLR = 5;

	public float hitForce = 100f;

	protected bool playSwingSound = true;

	public AudioClip[] swingSounds;

	public AudioClip[] hitSounds;

	public Color startColor = Color.white;

	public Color endColor = Color.white;

	private Color currentStartColor;

	private Color currentEndColor;

	public GameObject outterBase;

	public GameObject innerBase;

	protected override void Start()
	{
		base.Start();
		hitCount = 0;
		slashingPS.enableEmission = false;
		outterBase.GetComponent<tk2dSprite>().color = startColor;
		innerBase.GetComponent<tk2dSprite>().color = Color.white;
		boss = PlayScene.instance.GetBoss();
		lrLocations = new Vector3[lengthOfLR];
		lrInnerLocations = new Vector3[lengthOfLR];
		lr = base.gameObject.GetComponent<LineRenderer>();
		lr.SetVertexCount(lengthOfLR);
		lrInner = base.gameObject.GetComponentsInChildren<LineRenderer>()[1];
		lrInner.SetVertexCount(lengthOfLR);
		currentStartColor = startColor;
		currentEndColor = endColor;
		lr.SetColors(currentStartColor, currentStartColor);
		lrInner.SetColors(Color.white, currentStartColor);
		Vector3 zero = Vector3.zero;
		for (int i = 0; i < lengthOfLR; i++)
		{
			lrLocations[i] = zero;
			lrInnerLocations[i] = zero;
			lr.SetPosition(i, lrLocations[i]);
			lrInner.SetPosition(i, lrInnerLocations[i]);
		}
	}

	protected override void Update()
	{
		base.Update();
		Vector3 position = base.gameObject.transform.position;
		for (int num = lengthOfLR - 1; num > 0; num--)
		{
			lr.SetPosition(num, lrLocations[num - 1]);
			lrInner.SetPosition(num, lrInnerLocations[num - 1]);
			ref Vector3 reference = ref lrLocations[num];
			reference = lrLocations[num - 1];
			ref Vector3 reference2 = ref lrInnerLocations[num];
			reference2 = lrInnerLocations[num - 1];
		}
		lr.SetPosition(0, position);
		Vector3 vector = position;
		vector.z += -0.01f;
		lrInner.SetPosition(0, vector);
		lrLocations[0] = position;
		lrInnerLocations[0] = vector;
		if (lrLocations[0] - lrLocations[1] != Vector3.zero)
		{
			Quaternion localRotation = Quaternion.LookRotation(lrLocations[0] - lrLocations[1], new Vector3(0f, 0f, -1f));
			localRotation.x = 0f;
			localRotation.y = 0f;
			base.transform.localRotation = localRotation;
		}
		if (Vector3.Distance(lrLocations[0], lrLocations[1]) < 0.02f)
		{
			playSwingSound = true;
		}
		else if (playSwingSound && Vector3.Distance(lrLocations[0], lrLocations[1]) > 0.05f)
		{
			playSwingSound = false;
			GHTool.PlaySound(swingSounds, base.gameObject.transform.position);
		}
	}

	protected override void OnTriggerEnter(Collider iCollider)
	{
		GHTool.PlaySound(hitSounds, base.transform.position);
		PlayScene.instance.GetBoss().PlayFruitNinjaAction();
		PlayScene.instance.InstantiateManagedGO(hitPS, base.transform.position, Quaternion.identity);
		Quaternion iRotation = Quaternion.LookRotation(lrLocations[0] - lrLocations[1], new Vector3(0f, 0f, -1f));
		iRotation.x = 0f;
		iRotation.y = 0f;
		PlayScene.instance.InstantiateManagedGO(bloodPS, base.transform.position, iRotation);
		PlayScene.instance.mainCameraScript.shakeCamera(0.05f, 0.1f);
		currentStartColor.g -= 0.02f;
		currentEndColor.g -= 0.02f;
		outterBase.GetComponent<tk2dSprite>().color = currentStartColor;
		lr.SetColors(currentStartColor, currentEndColor);
		lrInner.SetColors(Color.white, currentStartColor);
		if ((bool)iCollider.gameObject.rigidbody)
		{
			iCollider.gameObject.rigidbody.AddForce((lrLocations[0] - lrLocations[1]) * hitForce);
		}
		hitCount++;
		PlayScene.instance.comboController.DisplayCombo(hitCount);
		if ((float)hitCount < LEVEL_TWO)
		{
			if (hitCount % 2 != 0)
			{
				PlayScene.instance.DropCoinsOnGround(1f);
			}
		}
		else if ((float)hitCount < LEVEL_THREE)
		{
			if (hitCount % 2 == 0)
			{
				PlayScene.instance.DropXPOnGround(1);
			}
		}
		else if ((float)hitCount < LEVEL_FOUR)
		{
			if (hitCount % 5 == 0)
			{
				PlayScene.instance.DropHeartsOnGround(1);
			}
		}
		else if (hitCount % 5 == 0 && hitCount < 145)
		{
			PlayScene.instance.DropDiamondsOnGround(1f);
		}
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		Vector3 to = iEndedPos;
		to.x += dragOffset.x;
		to.y += dragOffset.y;
		to.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, to, 0.5f);
	}
}
