using System.Collections;
using UnityEngine;

public class PlaygroundSandScript : StageObjectScript
{
	private const string SPRITE_SAND_BASE_NAME = "StagePlaygroundSandPile";

	private const float MIN_FORCE_TO_BREAK_SAND = 20f;

	private const float COLLISION_FORCE_NORMALIZER = 40f;

	private const int NUM_SAND_STATES = 5;

	private const float MAX_SAND_STATE_COOL_DOWN = 0.2f;

	public GameObject sandPSPrefab1;

	public GameObject sandPSPrefab2;

	public GameObject sandPSPrefab3;

	public GameObject sandWeaponPrefab;

	private int sandState;

	private float sandStateCoolDownTimer;

	public bool beenHit;

	public bool beenHitWithSwing;

	private bool swiped;

	protected override void Start()
	{
		base.Start();
		sandState = 0;
		beenHit = false;
		beenHitWithSwing = false;
	}

	protected override void Update()
	{
		base.Update();
		if (sandStateCoolDownTimer > 0f)
		{
			sandStateCoolDownTimer -= Time.deltaTime;
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
	}

	protected override void SwipeAction(Vector2 iSwipeNormalizedDirection, float iSwipeForce)
	{
		swiped = true;
		MonoBehaviour.print("Swiped");
		DoSandPS(iSwipeNormalizedDirection, iSwipeForce);
	}

	private void DoSandPS(Vector2 iSwipeDirection, float iSwipeForce)
	{
		Vector3 position = theTransform.position;
		position.z = -0.7f;
		Quaternion iRotation = Quaternion.LookRotation(iSwipeDirection, new Vector3(0f, 0f, -1f));
		iRotation.x = 0f;
		iRotation.y = 0f;
		if (iSwipeForce < 0.45f)
		{
			PlayScene.instance.InstantiateManagedGO(sandPSPrefab1, position, iRotation);
		}
		else if (iSwipeForce < 0.95f)
		{
			PlayScene.instance.InstantiateManagedGO(sandPSPrefab2, position, iRotation);
		}
		else
		{
			PlayScene.instance.InstantiateManagedGO(sandPSPrefab3, position, iRotation);
			WeaponScript component = (Object.Instantiate(sandWeaponPrefab, theTransform.position, Quaternion.identity) as GameObject).GetComponent<WeaponScript>();
			if (swiped)
			{
				component.GetComponent<SandPileWeaponScript>().cameFromSwipe = true;
				swiped = false;
			}
			LaunchWeapon(component, iSwipeDirection, iSwipeForce * 200f, iTapToAutoAim: false);
		}
		sandState++;
		if (sandState >= 5)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		sandStateCoolDownTimer = 0.2f;
		GHTool.ChangeSprite(base.gameObject, "StagePlaygroundSandPile" + sandState);
	}

	protected virtual void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 forward = Vector3.zero;
		if (iLaunchVector.sqrMagnitude > 0.001f)
		{
			forward = iLaunchVector;
		}
		else if (iTapToAutoAim)
		{
			BossScript boss = PlayScene.instance.GetBoss();
			Vector3 vector = (boss.head.transform.position - boss.body.transform.position) * Random.value + boss.body.transform.position;
			Vector3 position = iWeaponScript.transform.position;
			forward = vector - position;
		}
		else if (iLaunchVector.sqrMagnitude < 0.001f)
		{
			float num = -0.3f;
			float num2 = 0.3f;
			float x = (num - num2) * Random.value + num2;
			forward = new Vector3(x, 1f, 0f);
		}
		iWeaponScript.rigidbody.AddForce(forward.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}

	private void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.rigidbody == null)
		{
			return;
		}
		float sqrMagnitude = iCollider.rigidbody.velocity.sqrMagnitude;
		if (sqrMagnitude > 20f && sandStateCoolDownTimer <= 0f)
		{
			DoSandPS(iCollider.rigidbody.velocity, sqrMagnitude / 40f);
			beenHit = true;
			if (iCollider.name == "SwingTire")
			{
				beenHitWithSwing = true;
			}
			StartCoroutine(DelayRevertBeenHit());
		}
	}

	protected IEnumerator DelayRevertBeenHit()
	{
		yield return new WaitForSeconds(0.5f);
		beenHit = false;
		beenHitWithSwing = false;
	}
}
