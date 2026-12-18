using UnityEngine;

public class TapTitanWeaponScript : LWFWeaponScript
{
	public GameObject playerfxLWFPrefab;

	public AudioClip[] attackSounds;

	private WeaponLWFSprite[] playerfxLWFs = new WeaponLWFSprite[4];

	private int currentAttackAnimation = 1;

	private const int numOfAttackAnimation = 4;

	protected override void Start()
	{
		base.Start();
		for (int i = 0; i < 4; i++)
		{
			GameObject gameObject = Object.Instantiate(playerfxLWFPrefab, lwfScript.gameObject.transform.position, Quaternion.identity);
			gameObject.transform.parent = lwfScript.gameObject.transform;
			gameObject.SetActive(value: true);
			if (i < 4)
			{
				playerfxLWFs[i] = gameObject.GetComponent<WeaponLWFSprite>();
			}
		}
		PlayerTap(base.gameObject.transform.position);
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan)
		{
			PlayerTap(iBeganPos);
		}
		base.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
	}

	protected override void AnimationCompleteHandler(int startFrame, int endFrame)
	{
		PlayIdleAnimation();
	}

	public void PlayerTap(Vector3 tapPosition)
	{
		PlayHitAnimation();
		base.transform.position = new Vector3(tapPosition.x, base.transform.position.y, base.transform.position.z);
		if (lwfScript.lwfSprite.weaponActiveDelegate != null)
		{
			lwfScript.lwfSprite.weaponActiveDelegate(isActive: false);
			lwfScript.lwfSprite.weaponActiveDelegate(isActive: true);
		}
	}

	protected void PlayIdleAnimation()
	{
		if (lwfScript.lwfSprite.weaponActiveDelegate != null)
		{
			lwfScript.lwfSprite.weaponActiveDelegate(isActive: false);
		}
		lwfScript.PlayAnimation(GetIdleAnimation(), loop: true);
	}

	private WeaponLWFSprite.Animations GetIdleAnimation()
	{
		if (base.weaponLevelInInt == 1)
		{
			return WeaponLWFSprite.Animations.Anim5;
		}
		return WeaponLWFSprite.Animations.Anim0;
	}

	protected void PlayHitAnimation()
	{
		WeaponLWFSprite.Animations animations = currentAttackAnimation + GetIdleAnimation();
		lwfScript.PlayAnimation(animations, loop: false);
		SoundManager.instance.PlaySound(attackSounds, base.transform.position);
		playerfxLWFs[currentAttackAnimation - 1].PlayAnimation(animations, looped: false);
		currentAttackAnimation = 1 + (currentAttackAnimation - 1 + 1) % 4;
	}
}
