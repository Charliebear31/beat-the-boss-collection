using UnityEngine;

public class FistMissileWeaponScript : ArrowWeaponScript
{
	public delegate void MissileHitDelegate();

	public float hoverDuration = 1.35f;

	private bool isHovering = true;

	public float hoveringMovementFrequency = 0.35f;

	public float hoveringVelocity = 0.2f;

	private bool hoveringUp = true;

	private Vector3 hoveringVelocityUp;

	private Vector3 hoveringVelocityDown;

	public AudioClip endHoveringSound;

	public float[] fingerChance = new float[2] { 0f, 0.3f };

	public string fingerImage = "FistMissileFinger";

	public MissileHitDelegate missileHitDelegate;

	protected override void Start()
	{
		base.Start();
		Invoke("EndHovering", hoverDuration);
		hoveringVelocityUp = Vector3.up * hoveringVelocity;
		hoveringVelocityDown = Vector3.down * hoveringVelocity;
		InvokeRepeating("ChangeHoveringDirection", 0f, hoveringMovementFrequency);
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		Quaternion rotation = Quaternion.LookRotation(boss.body.transform.position - base.gameObject.transform.position, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.gameObject.transform.rotation = rotation;
	}

	protected override void FixedUpdate()
	{
		if (isHovering)
		{
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			Quaternion b = Quaternion.LookRotation(boss.body.transform.position - base.gameObject.transform.position, new Vector3(0f, 0f, -1f));
			b.x = 0f;
			b.y = 0f;
			base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, b, Time.deltaTime * homingRotateSpeed);
		}
		else
		{
			base.FixedUpdate();
		}
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		Vector3 position = theTransform.position;
		position.z += Random.Range(-1E-05f, -0.001f);
		theTransform.position = position;
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (theTransform.position.x < boss.head.transform.position.x)
		{
			base.gameObject.GetComponent<tk2dSprite>().FlipX = true;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && missileHitDelegate != null)
		{
			missileHitDelegate();
		}
		base.OnCollisionEnter(iCollision);
	}

	protected void EndHovering()
	{
		isHovering = false;
		CancelInvoke("ChangeHoveringDirection");
		base.gameObject.GetComponent<Rigidbody>().velocity = Vector3.zero;
		SoundManager.instance.PlaySound(endHoveringSound, base.transform.position);
		if (!(Random.value < fingerChance[base.weaponLevelInInt]))
		{
			return;
		}
		tk2dSprite[] componentsInChildren = base.gameObject.GetComponentsInChildren<tk2dSprite>();
		componentsInChildren[0].SetSprite(fingerImage);
		if (isCustomizable)
		{
			componentsInChildren[1].SetSprite(fingerImage + "_gradient");
			WeaponCustomizationSprite[] array = weaponCustomizationSprites;
			foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
			{
				weaponCustomizationSprite.SetSkin(currentSkin);
			}
		}
	}

	private void ChangeHoveringDirection()
	{
		hoveringUp = !hoveringUp;
		if (hoveringUp)
		{
			base.gameObject.GetComponent<Rigidbody>().velocity = hoveringVelocityUp;
		}
		else
		{
			base.gameObject.GetComponent<Rigidbody>().velocity = hoveringVelocityDown;
		}
	}
}
