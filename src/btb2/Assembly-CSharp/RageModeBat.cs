using UnityEngine;

public class RageModeBat : MonoBehaviour
{
	private Vector3 posAtStart;

	private float runTimer;

	private float xVariance = 1f;

	private float yVariance = 1f;

	private float directionModifier = 1f;

	private void Start()
	{
		posAtStart = base.transform.position;
		xVariance = Random.Range(1f, 2.5f);
		yVariance = Random.Range(0.75f, 1.65f);
		directionModifier = ((Random.value < 0.5f) ? 1 : (-1));
		posAtStart = new Vector3(directionModifier * posAtStart.x, posAtStart.y, posAtStart.z);
	}

	private void Reset()
	{
		runTimer = 0f;
		xVariance = Random.Range(1f, 2.5f);
		yVariance = Random.Range(0.75f, 2f);
	}

	private void Update()
	{
		runTimer += Time.deltaTime;
		base.transform.position = posAtStart + directionModifier * xVariance * runTimer * Vector3.right + directionModifier * yVariance * Mathf.Sin(runTimer) * Vector3.up;
		if ((directionModifier > 0f && base.transform.position.x > 40f) || (directionModifier < 0f && base.transform.position.x < -40f))
		{
			Reset();
		}
	}
}
