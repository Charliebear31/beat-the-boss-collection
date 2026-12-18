using UnityEngine;

public class FishMarketCoffeeManagerScript : StageObjectScript
{
	public GameObject coffeeCup;

	public float cooldown = 10f;

	protected bool used;

	protected float timer;

	protected Vector3 orgPos;

	protected override void Start()
	{
		base.Start();
		orgPos = base.transform.position;
	}

	protected override void Update()
	{
		base.Update();
		if (timer > 0f)
		{
			timer -= Time.deltaTime;
		}
		if (timer <= 0f && used)
		{
			base.transform.position = orgPos;
			used = false;
			base.collider.enabled = true;
		}
	}

	protected override void SwipeAction(Vector2 iSwipeNormalizedDirection, float iSwipeForce)
	{
		if (!used && coffeeCup != null)
		{
			base.SwipeAction(iSwipeNormalizedDirection, iSwipeForce);
			base.collider.enabled = false;
			GameObject gameObject = Object.Instantiate(coffeeCup, new Vector3(base.transform.position.x, base.transform.position.y, PlayScene.instance.GetBossBodyTransform().position.z), Quaternion.identity) as GameObject;
			if (gameObject != null)
			{
				gameObject.rigidbody.AddForce(iSwipeNormalizedDirection.x * 5f, iSwipeNormalizedDirection.y * 5f, 0f, ForceMode.VelocityChange);
				gameObject.AddComponent<destroyThisTimed>().destroyTime = 5f;
			}
			base.transform.position = GHConst.POS_OFF_SCREEN;
			used = true;
			timer = cooldown;
		}
	}
}
