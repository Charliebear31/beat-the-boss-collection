using System.Collections;
using UnityEngine;

public class ExactoKnifeWeaponScript : SlashWeaponScript
{
	public Transform rotationPoint;

	public GameObject blade;

	public GameObject scissor;

	public float severLimbChance;

	protected bool hasSlashStarted;

	protected bool usingScissor;

	protected override void Start()
	{
		base.Start();
		blade.transform.RotateAround(rotationPoint.position, Vector3.forward, 180f);
		scissor.transform.RotateAround(rotationPoint.position, Vector3.forward, 180f);
	}

	protected override void Update()
	{
		if (hasSlashStarted && base.transform.position == GHConst.POS_OFF_SCREEN)
		{
			if (usingScissor)
			{
				usingScissor = false;
				scissor.GetComponent<SpriteAnimationScript>().isAnimating = false;
				scissor.GetComponent<tk2dSprite>().spriteId = scissor.GetComponent<tk2dSprite>().GetSpriteIdByName("ExactoKnife52");
				scissor.transform.RotateAround(rotationPoint.position, Vector3.forward, 180f);
			}
			else
			{
				blade.transform.RotateAround(rotationPoint.position, Vector3.forward, 180f);
			}
			hasSlashStarted = false;
		}
		base.Update();
	}

	protected override void OnTriggerEnter(Collider iCollider)
	{
		base.OnTriggerEnter(iCollider);
		if (GameModel.IsRatedR() && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && Random.value < severLimbChance && iCollider.gameObject.name != "head")
		{
			BS.SeverBossLimb(iCollider.gameObject);
		}
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		base.DoSlash(iTouchedGO, iBeganPos, iEndedPos);
		if (!hasSlashStarted)
		{
			if (base.weaponLevelInInt == 1)
			{
				explosionCoolDown = 0.08f;
			}
			int num = Random.Range(1, 6);
			if (num <= 4)
			{
				blade.GetComponent<tk2dSprite>().spriteId = blade.GetComponent<tk2dSprite>().GetSpriteIdByName("ExactoKnife" + num);
				StartCoroutine(rotateBladeIn(0.2f, 10f));
			}
			else
			{
				usingScissor = true;
				StartCoroutine(rotateScissorIn(0.2f, 10f));
			}
			hasSlashStarted = true;
		}
	}

	protected IEnumerator rotateBladeIn(float duration, float iterations)
	{
		for (int i = 0; i < (int)iterations; i++)
		{
			blade.transform.RotateAround(rotationPoint.position, Vector3.back, 180f / iterations);
			yield return new WaitForSeconds(duration / iterations);
		}
	}

	protected IEnumerator rotateScissorIn(float duration, float iterations)
	{
		scissor.GetComponent<SpriteAnimationScript>().isAnimating = true;
		for (int i = 0; i < (int)iterations; i++)
		{
			scissor.transform.RotateAround(rotationPoint.position, Vector3.back, 180f / iterations);
			yield return new WaitForSeconds(duration / iterations);
		}
	}
}
