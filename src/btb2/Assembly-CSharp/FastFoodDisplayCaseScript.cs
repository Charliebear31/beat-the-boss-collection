using UnityEngine;

public class FastFoodDisplayCaseScript : StageObjectScript
{
	protected tk2dSprite mySprite;

	public GameObject weaponPartToEnable;

	public string spriteName = "StageFastFoodGlass";

	protected int damageLevel;

	protected int explosionsHad;

	public int explosionsPerDamageLevel = 5;

	public int maxDamage = 3;

	public AudioClip glassDamageSound;

	protected override void Start()
	{
		base.Start();
		mySprite = GetComponent<tk2dSprite>();
		if (mySprite == null)
		{
			Debug.LogError("Fast Food Display Case can't find sprite");
		}
	}

	public void DetonateAction()
	{
		explosionsHad++;
		if (explosionsHad % explosionsPerDamageLevel != 0 || damageLevel >= maxDamage)
		{
			return;
		}
		damageLevel++;
		mySprite.spriteId = mySprite.GetSpriteIdByName(spriteName + damageLevel);
		if (glassDamageSound != null)
		{
			GHTool.PlaySound(glassDamageSound, base.transform.position);
		}
		MonoBehaviour.print("dmglvl " + damageLevel + " " + maxDamage);
		if (damageLevel == maxDamage)
		{
			MonoBehaviour.print(spriteName);
			if (weaponPartToEnable != null)
			{
				weaponPartToEnable.GetComponent<WeaponPartStageObjectScript>().canClick = true;
			}
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective23).objectiveState == ObjectiveState.Showing && spriteName == "StageHallwayMidWallDecoGlass")
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective23);
			}
		}
	}
}
