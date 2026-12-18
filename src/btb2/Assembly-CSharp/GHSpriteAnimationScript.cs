using UnityEngine;

public class GHSpriteAnimationScript : MonoBehaviour
{
	public float AnimationRate = 1f;

	public bool isAnimating = true;

	public int minframe;

	public int maxframe;

	public string spriteName = string.Empty;

	public bool isEndOfAnimation;

	public bool isLooping = true;

	private tk2dSprite mySprite;

	public int currentFrame;

	private float timer;

	private void Awake()
	{
		mySprite = GetComponent<tk2dSprite>();
		currentFrame = minframe;
	}

	private void Update()
	{
		if (!isAnimating)
		{
			return;
		}
		if (timer < AnimationRate)
		{
			timer += Time.deltaTime;
			return;
		}
		mySprite = GetComponent<tk2dSprite>();
		timer = 0f;
		if (currentFrame < maxframe + 1)
		{
			int spriteIdByName = mySprite.GetSpriteIdByName(string.Empty + spriteName + currentFrame);
			mySprite.spriteId = spriteIdByName;
			currentFrame++;
		}
		else if (isLooping)
		{
			currentFrame = minframe;
			int spriteIdByName2 = mySprite.GetSpriteIdByName(string.Empty + spriteName + currentFrame);
			mySprite.spriteId = spriteIdByName2;
			currentFrame++;
		}
	}

	public void SetFrame(int i)
	{
		int spriteIdByName = mySprite.GetSpriteIdByName(spriteName + i);
		mySprite.spriteId = spriteIdByName;
	}
}
