using UnityEngine;

public class FastFoodMouseTileScript : StageObjectScript
{
	protected bool isOpen;

	public GameObject openTile;

	public GameObject closeTile;

	public GameObject mouseInTile;

	public GameObject partToEnable;

	public float timeBetweenShowMouse = 10f;

	public float randomExtraTimeBetweenShowMouse = 3f;

	public float mouseShownTime = 3.5f;

	protected float mouseShowTimer;

	protected float showMouseTimer = 10f;

	protected bool isShowingMouse;

	public GameObject mousePrefab;

	public AudioClip tileOpenSound;

	protected override void Update()
	{
		base.Update();
		if (!isOpen)
		{
			return;
		}
		if (!isShowingMouse)
		{
			showMouseTimer -= Time.deltaTime;
			if (showMouseTimer <= 0f)
			{
				isShowingMouse = true;
				if (mouseInTile != null)
				{
					mouseInTile.renderer.enabled = true;
				}
				mouseShowTimer = mouseShownTime;
			}
			return;
		}
		mouseShowTimer -= Time.deltaTime;
		if (mouseShowTimer <= 0f)
		{
			if (mouseInTile != null)
			{
				mouseInTile.renderer.enabled = false;
			}
			showMouseTimer = timeBetweenShowMouse + (Random.value - 0.5f) * 2f * randomExtraTimeBetweenShowMouse;
			isShowingMouse = false;
			canClick = true;
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (!isOpen)
		{
			isOpen = true;
			openTile.renderer.enabled = true;
			closeTile.renderer.enabled = false;
			if (tileOpenSound != null)
			{
				GHTool.PlaySound(tileOpenSound, base.transform.position);
			}
			if (partToEnable != null && partToEnable.GetComponent<StageObjectScript>() != null)
			{
				partToEnable.GetComponent<StageObjectScript>().canClick = true;
				partToEnable.collider.enabled = true;
			}
			showMouseTimer = timeBetweenShowMouse + (Random.value - 0.5f) * 2f * randomExtraTimeBetweenShowMouse;
		}
		if (!isShowingMouse || !(mousePrefab != null))
		{
			return;
		}
		canClick = false;
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(mousePrefab);
		Vector3 position = base.transform.position + Vector3.down * 0.1f;
		position.z = -0.54f;
		gameObject.transform.position = position;
		if (mouseInTile != null)
		{
			mouseInTile.renderer.enabled = false;
		}
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective19).objectiveState == ObjectiveState.Showing)
		{
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective21).objectiveState == ObjectiveState.Locked)
			{
				GameModel.instance.UnlockObjective(ObjectiveID.Objective21);
			}
			GameModel.instance.CompleteObjective(ObjectiveID.Objective19);
		}
	}
}
