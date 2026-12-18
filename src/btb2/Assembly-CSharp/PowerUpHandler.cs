using UnityEngine;

public class PowerUpHandler : MonoBehaviour
{
	public GameObject powerUpGridGO;

	public GameObject powerUpItemPrefab;

	private GameObject[] allPowerUpGO;

	public void Start()
	{
		allPowerUpGO = new GameObject[GHConst.POWER_UP_ID_COUNT];
		PopulatePowerUpList();
	}

	public void Update()
	{
	}

	public void PopulatePowerUpList()
	{
	}

	public void ClosePanelDelegate()
	{
		Object.Destroy(base.gameObject);
	}
}
