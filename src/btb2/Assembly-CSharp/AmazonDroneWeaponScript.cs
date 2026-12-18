using UnityEngine;

public class AmazonDroneWeaponScript : WeaponScript
{
	private float startingYPos;

	private float yOffset;

	private bool movingIn = true;

	private bool hoverDropping;

	private bool movingOut;

	private bool movingRight;

	private bool droppedPackage;

	private float topSpeed = 5f;

	private float accel = 25f;

	private float speed = 5f;

	private float attackPos;

	public WeaponScript package;

	protected override void Start()
	{
		base.Start();
		speed += Random.Range(-1f, 1f);
		accel += Random.Range(-4f, 4f);
		base.transform.parent = PlayScene.instance.mainCamera.transform;
		startingYPos = PlayScene.instance.mainCamera.orthographicSize * 0.7f;
		yOffset = 0.1f;
		movingRight = Random.value < 0.5f;
		theTransform.localPosition = new Vector3(7 * ((!movingRight) ? 1 : (-1)), PlayScene.instance.mainCamera.orthographicSize + Random.Range(-0.1f, 0.2f), -0.74f);
	}

	public override void InitWeaponScript(GameObject iTouchedGO, Vector3 iWeaponPosition, WeaponLevel iWeaponLevel)
	{
		base.InitWeaponScript(iTouchedGO, iWeaponPosition, iWeaponLevel);
		attackPos = iWeaponPosition.x;
	}

	protected override void Update()
	{
		base.Update();
		base.transform.localRotation = Quaternion.Euler(speed / topSpeed * (float)((!movingRight) ? (-20) : 20) * Vector3.back);
		if (movingIn)
		{
			base.transform.position += Time.deltaTime * speed * ((!movingRight) ? Vector3.left : Vector3.right);
			base.transform.position += Time.deltaTime * 0.07f * speed * Vector3.down;
			if (movingRight && base.transform.position.x >= attackPos)
			{
				movingIn = false;
				hoverDropping = true;
			}
			else if (!movingRight && base.transform.position.x <= attackPos)
			{
				movingIn = false;
				hoverDropping = true;
			}
		}
		else if (hoverDropping)
		{
			speed -= Time.deltaTime * accel;
			if (speed <= 0f - topSpeed)
			{
				hoverDropping = false;
				movingOut = true;
				package.enabled = true;
				package.InitWeaponScript(package.transform.position, base.weaponLevelInInt);
				package.rigidbody.isKinematic = false;
				package.collider.enabled = true;
				package.transform.parent = null;
				droppedPackage = true;
			}
			base.transform.position += Time.deltaTime * speed * ((!movingRight) ? Vector3.left : Vector3.right);
			base.transform.position += Time.deltaTime * 0.05f * speed * Vector3.up;
		}
		else if (movingOut)
		{
			speed += Time.deltaTime * accel;
			base.transform.position += Time.deltaTime * speed * ((!movingRight) ? Vector3.left : Vector3.right);
			base.transform.position += Time.deltaTime * 0.07f * speed * Vector3.up;
			if (speed >= topSpeed * 4f)
			{
				DestroyWeapon();
			}
		}
	}
}
