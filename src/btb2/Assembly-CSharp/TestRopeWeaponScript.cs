using UnityEngine;

public class TestRopeWeaponScript : MonoBehaviour
{
	public GameObject[] ropeSections;

	private LineRenderer theRenderer;

	public double updateRate = 0.019999999552965164;

	protected double timestamp;

	private void Start()
	{
		theRenderer = base.gameObject.GetComponent<LineRenderer>();
		theRenderer.SetPosition(0, base.transform.position);
		for (int i = 1; i < ropeSections.Length; i++)
		{
			theRenderer.SetPosition(i, ropeSections[i].gameObject.transform.position);
		}
	}

	private void Update()
	{
		if ((double)Time.fixedTime - timestamp > updateRate)
		{
			timestamp = Time.time;
			for (int i = 0; i < ropeSections.Length; i++)
			{
				theRenderer.SetPosition(i, ropeSections[i].gameObject.transform.position);
			}
		}
	}
}
