using UnityEngine;

public class ZProjectileScript : MonoBehaviour
{
	protected float currentTime;

	private bool isAnimating;

	protected float flyDuration;

	protected float aScale;

	protected float bScale;

	protected float aX;

	protected float bX;

	protected float aY;

	protected float bY;

	protected float currentX;

	protected float currentY;

	protected float currentScale;

	private void Start()
	{
	}

	private void Update()
	{
		if (isAnimating)
		{
			currentTime += Time.deltaTime;
			if (currentTime <= flyDuration)
			{
				float num = currentTime * currentTime;
				currentScale = aScale * num + bScale;
				currentX = aX * num + bX;
				currentY = aY * num + bY;
				base.transform.localScale = new Vector3(currentScale, currentScale, 1f);
				base.transform.position = new Vector3(currentX, currentY, base.transform.position.z);
			}
			else
			{
				Object.Destroy(base.gameObject);
			}
		}
	}

	public void PlayAnimation(Vector2 iStartPosition, Vector2 iEndPosition, float iStartScale, float iEndScale, float iFlyDuration)
	{
		isAnimating = true;
		flyDuration = iFlyDuration;
		float num = iFlyDuration * iFlyDuration;
		base.transform.position = new Vector3(iStartPosition.x, iStartPosition.y, -0.7f);
		base.transform.localScale = new Vector3(iStartScale, iStartScale, 1f);
		currentTime = 0f;
		bScale = iStartScale;
		aScale = (iEndScale - bScale) / num;
		bX = iStartPosition.x;
		aX = (iEndPosition.x - bX) / num;
		bY = iStartPosition.y;
		aY = (iEndPosition.y - bY) / num;
	}
}
