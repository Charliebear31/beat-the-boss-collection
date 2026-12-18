using System.Collections;
using UnityEngine;

public class CandyShopStageScript : StageScript
{
	public GameObject gumballPrefab;

	public GameObject gumballBombPrefab;

	public Transform gumballLaunchPosition;

	public GameObject candyWeaponPrefab;

	public Transform candyWeaponSpawnPostiion;

	public CandyShopBackgroundCandiesScript bgCandies;

	public GameObject[] candyPrefabs;

	public Transform[] candySpawnPositions;

	public CandyShopSatoScript theSato;

	private Vector3 STAGE_POS = new Vector3(0f, -0.297f, 0f);

	protected override void Start()
	{
		StartCoroutine(OccasionallySpawnBomb());
		StartCoroutine(OccasionallyShowSato());
		base.Start();
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.gameObject.transform.localPosition = STAGE_POS;
			CameraFollowScript component = base.gameObject.GetComponent<CameraFollowScript>();
			if (component != null)
			{
				component.minY *= 1.333f;
				component.maxY = 1.333f;
			}
		}
	}

	public void HandleCandyButton()
	{
		StartCoroutine(SpawnCandies());
	}

	public void HandleBGCandyButton()
	{
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(candyWeaponPrefab);
		CandyShopCandyWeaponScript component = gameObject.GetComponent<CandyShopCandyWeaponScript>();
		component.Init(candyWeaponSpawnPostiion.position, 0, this);
	}

	public void HandleWeaponCallback()
	{
		bgCandies.Reenable();
	}

	private IEnumerator SpawnCandies()
	{
		int amount = 15;
		int spawner2 = 0;
		for (int i = 0; i < amount; i++)
		{
			GameObject candyGO = WeaponManagerHandler.InstantiateWeapon(candyPrefabs[Random.Range(0, candyPrefabs.Length)]);
			candyGO.GetComponent<WeaponScript>().InitWeaponScript(candySpawnPositions[spawner2].position, 0);
			spawner2++;
			spawner2 %= candySpawnPositions.Length;
			yield return new WaitForSeconds(0.2f);
		}
	}

	private IEnumerator OccasionallyShowSato()
	{
		while (true)
		{
			yield return new WaitForSeconds(Random.Range(90, 180));
			theSato.ShowSato();
			yield return new WaitForSeconds(Random.Range(30, 45));
			theSato.HideSato();
		}
	}

	private IEnumerator OccasionallySpawnBomb()
	{
		while (true)
		{
			yield return new WaitForSeconds(Random.Range(120f, 180f));
			GameObject gumballGO = WeaponManagerHandler.InstantiateWeapon(gumballBombPrefab);
			CandyShopGumballBomb weaponScript = gumballGO.GetComponent<CandyShopGumballBomb>();
			weaponScript.InitWeaponScript(gumballLaunchPosition.position, 0);
			Vector3 launchDirection = PlayScene.instance.GetBossHeadTransform().position - gumballGO.transform.position;
			gumballGO.rigidbody.AddForce(launchDirection.normalized * Random.Range(100f, 200f));
		}
	}

	public void EjectGumball()
	{
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(gumballPrefab);
		CandyShopGumballWeaponScript component = gameObject.GetComponent<CandyShopGumballWeaponScript>();
		component.InitWeaponScript(gumballLaunchPosition.position, 0);
		Vector3 vector = PlayScene.instance.GetBossHeadTransform().position - gameObject.transform.position;
		gameObject.rigidbody.AddForce(vector.normalized * Random.Range(100f, 500f));
	}
}
