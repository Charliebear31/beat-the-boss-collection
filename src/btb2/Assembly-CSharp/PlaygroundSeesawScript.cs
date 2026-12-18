using System.Collections;
using UnityEngine;

public class PlaygroundSeesawScript : StageObjectScript
{
	public tk2dSprite seesawSprite;

	public GameObject seesawStandGO;

	public float seesawImpulseForce = 160f;

	public GameObject weaponPartUnderSeesaw;

	public AudioClip seasawSound;

	public AudioClip impactBossSound;

	private static string SPRITE_SEESAW_UP = "StagePlaygroundSeesawUp";

	private static string SPRITE_SEESAW_DOWN = "StagePlaygroundSeesawDown";

	private static Vector3 POS_SEESAW_UP = new Vector3(0.03f, -0.2f, 0f);

	private static Vector3 POS_SEESAW_DOWN = new Vector3(-0.076f, -0.276f, 0f);

	private bool isSeesawUp;

	protected override void Awake()
	{
		base.Awake();
		if (seesawSprite == null)
		{
			seesawSprite = base.gameObject.GetComponent<tk2dSprite>();
		}
		if (seesawStandGO == null)
		{
			Debug.LogError("seesawStandGO is NULL. Need to drag it in man~!");
		}
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void TouchAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iCurrentPos, TouchType iTouchType)
	{
		base.TouchAction(iTouchedGO, iBeganPos, iCurrentPos, iTouchType);
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (seesawStandGO == null)
		{
			Debug.LogError("seesawStandGO is NULL. Need to drag it in!");
			return;
		}
		GHTool.PlaySound(seasawSound, base.transform.position);
		int num = 0;
		if (isSeesawUp)
		{
			num = seesawSprite.GetSpriteIdByName(SPRITE_SEESAW_DOWN);
			seesawStandGO.transform.localPosition = POS_SEESAW_DOWN;
			if (weaponPartUnderSeesaw != null)
			{
				weaponPartUnderSeesaw.transform.localPosition += new Vector3(0f, 0f, 1f);
			}
			StopCoroutine("WaitAndMoveSeesawStandUp");
		}
		else
		{
			num = seesawSprite.GetSpriteIdByName(SPRITE_SEESAW_UP);
			Collider[] array = Physics.OverlapSphere(seesawStandGO.transform.position, 0.16f);
			for (int i = 0; i < array.Length; i++)
			{
				GameObject gameObject = array[i].gameObject;
				Rigidbody rigidbody = gameObject.rigidbody;
				if (rigidbody != null)
				{
					rigidbody.AddForce(Random.Range(-50, 50), seesawImpulseForce, 0f, ForceMode.Impulse);
				}
				if (gameObject.tag == GHConst.TAG_BODY_PART)
				{
					GHTool.PlaySound(impactBossSound, base.transform.position);
				}
			}
			if (weaponPartUnderSeesaw != null)
			{
				weaponPartUnderSeesaw.transform.localPosition += new Vector3(0f, 0f, -1f);
			}
			StopCoroutine("WaitAndMoveSeesawStandUp");
			StartCoroutine("WaitAndMoveSeesawStandUp");
		}
		if (num > 0)
		{
			seesawSprite.spriteId = num;
			isSeesawUp = !isSeesawUp;
		}
	}

	public bool checkSeesaw()
	{
		return isSeesawUp;
	}

	public void flipSeesaw()
	{
		ClickAction(base.transform.position, base.transform.position);
	}

	protected IEnumerator WaitAndMoveSeesawStandUp()
	{
		yield return new WaitForSeconds(0.3f);
		if (isSeesawUp)
		{
			flipSeesaw();
		}
	}
}
