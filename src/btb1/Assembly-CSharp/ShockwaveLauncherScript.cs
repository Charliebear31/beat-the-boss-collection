using System.Collections;
using UnityEngine;

public class ShockwaveLauncherScript : LauncherScript
{
	public GameObject[] FlamePSPrefab;

	public Vector3 cockToPosition;

	protected bool flamePSStarted;

	protected GameObject loader;

	protected override void Start()
	{
		base.Start();
		Transform transform = base.gameObject.transform.FindChild("shockwaveLoader");
		if (transform != null)
		{
			loader = transform.gameObject;
		}
		startEmitters();
	}

	public override bool DecrementAmmoAndReload()
	{
		if (!flamePSStarted && !IsReloadingAmmo())
		{
			startEmitters();
		}
		if (ammoRemain <= 1)
		{
			stopEmitters();
			CockLoader();
		}
		return base.DecrementAmmoAndReload();
	}

	protected void startEmitters()
	{
		if (FlamePSPrefab[base.CurrentLevel] != null)
		{
			MonoBehaviour.print("creating shockwave ps");
			GameObject gameObject = Object.Instantiate(FlamePSPrefab[base.CurrentLevel]) as GameObject;
			gameObject.transform.rotation = base.transform.rotation;
			gameObject.transform.parent = base.transform;
			gameObject.transform.localPosition = new Vector3(0.05f, -1.6f, 0f);
		}
		flamePSStarted = true;
	}

	protected void stopEmitters()
	{
		flamePSStarted = false;
	}

	protected void CockLoader()
	{
		StartCoroutine(CockLoaderHelper());
	}

	protected IEnumerator CockLoaderHelper()
	{
		if (loader != null)
		{
			yield return new WaitForSeconds(0.3f);
			GHUtility.MoveTo(loader, loader.transform.localPosition + cockToPosition, AMMO_RELOAD_TIME[base.CurrentLevel] / 5f);
			yield return new WaitForSeconds(AMMO_RELOAD_TIME[base.CurrentLevel] / 5f);
			GHUtility.MoveTo(loader, loader.transform.localPosition - cockToPosition, AMMO_RELOAD_TIME[base.CurrentLevel] / 5f);
			yield return new WaitForSeconds(AMMO_RELOAD_TIME[base.CurrentLevel] / 5f);
		}
		else
		{
			yield return new WaitForSeconds(AMMO_RELOAD_TIME[base.CurrentLevel]);
		}
	}
}
