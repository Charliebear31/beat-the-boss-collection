using System;
using System.Collections.Generic;

namespace LWF;

public class ButtonEventHandlers
{
	public enum Type
	{
		LOAD,
		UNLOAD,
		ENTERFRAME,
		UPDATE,
		RENDER,
		PRESS,
		RELEASE,
		ROLLOVER,
		ROLLOUT,
		KEYPRESS
	}

	private List<Action<Button>> load;

	private List<Action<Button>> unload;

	private List<Action<Button>> enterFrame;

	private List<Action<Button>> update;

	private List<Action<Button>> render;

	private List<Action<Button>> press;

	private List<Action<Button>> release;

	private List<Action<Button>> rollOver;

	private List<Action<Button>> rollOut;

	private List<Action<Button, int>> keyPress;

	public ButtonEventHandlers()
	{
		load = new List<Action<Button>>();
		unload = new List<Action<Button>>();
		enterFrame = new List<Action<Button>>();
		update = new List<Action<Button>>();
		render = new List<Action<Button>>();
		press = new List<Action<Button>>();
		release = new List<Action<Button>>();
		rollOver = new List<Action<Button>>();
		rollOut = new List<Action<Button>>();
		keyPress = new List<Action<Button, int>>();
	}

	public void Clear()
	{
		load.Clear();
		unload.Clear();
		enterFrame.Clear();
		update.Clear();
		render.Clear();
		press.Clear();
		release.Clear();
		rollOver.Clear();
		rollOut.Clear();
		keyPress.Clear();
	}

	public void Clear(Type type)
	{
		switch (type)
		{
		case Type.LOAD:
			load.Clear();
			break;
		case Type.UNLOAD:
			unload.Clear();
			break;
		case Type.ENTERFRAME:
			enterFrame.Clear();
			break;
		case Type.UPDATE:
			update.Clear();
			break;
		case Type.RENDER:
			render.Clear();
			break;
		case Type.PRESS:
			press.Clear();
			break;
		case Type.RELEASE:
			release.Clear();
			break;
		case Type.ROLLOVER:
			rollOver.Clear();
			break;
		case Type.ROLLOUT:
			rollOut.Clear();
			break;
		case Type.KEYPRESS:
			keyPress.Clear();
			break;
		}
	}

	public void Add(ButtonEventHandlers handlers)
	{
		if (handlers != null)
		{
			handlers.load.ForEach(delegate(Action<Button> h)
			{
				load.Add(h);
			});
			handlers.unload.ForEach(delegate(Action<Button> h)
			{
				unload.Add(h);
			});
			handlers.enterFrame.ForEach(delegate(Action<Button> h)
			{
				enterFrame.Add(h);
			});
			handlers.update.ForEach(delegate(Action<Button> h)
			{
				update.Add(h);
			});
			handlers.render.ForEach(delegate(Action<Button> h)
			{
				render.Add(h);
			});
			handlers.press.ForEach(delegate(Action<Button> h)
			{
				press.Add(h);
			});
			handlers.release.ForEach(delegate(Action<Button> h)
			{
				release.Add(h);
			});
			handlers.rollOver.ForEach(delegate(Action<Button> h)
			{
				rollOver.Add(h);
			});
			handlers.rollOut.ForEach(delegate(Action<Button> h)
			{
				rollOut.Add(h);
			});
			handlers.keyPress.ForEach(delegate(Action<Button, int> h)
			{
				keyPress.Add(h);
			});
		}
	}

	public void Add(Action<Button> l = null, Action<Button> u = null, Action<Button> e = null, Action<Button> up = null, Action<Button> r = null, Action<Button> p = null, Action<Button> rl = null, Action<Button> rOver = null, Action<Button> rOut = null, Action<Button, int> k = null)
	{
		if (l != null)
		{
			load.Add(l);
		}
		if (u != null)
		{
			unload.Add(u);
		}
		if (e != null)
		{
			enterFrame.Add(e);
		}
		if (up != null)
		{
			update.Add(up);
		}
		if (r != null)
		{
			render.Add(r);
		}
		if (p != null)
		{
			press.Add(p);
		}
		if (rl != null)
		{
			release.Add(rl);
		}
		if (rOver != null)
		{
			rollOver.Add(rOver);
		}
		if (rOut != null)
		{
			rollOut.Add(rOut);
		}
		if (k != null)
		{
			keyPress.Add(k);
		}
	}

	public void Remove(Action<Button> l = null, Action<Button> u = null, Action<Button> e = null, Action<Button> up = null, Action<Button> r = null, Action<Button> p = null, Action<Button> rl = null, Action<Button> rOver = null, Action<Button> rOut = null, Action<Button, int> k = null)
	{
		if (l != null)
		{
			load.RemoveAll((Action<Button> h) => h == l);
		}
		if (u != null)
		{
			unload.RemoveAll((Action<Button> h) => h == u);
		}
		if (e != null)
		{
			enterFrame.RemoveAll((Action<Button> h) => h == e);
		}
		if (up != null)
		{
			update.RemoveAll((Action<Button> h) => h == up);
		}
		if (r != null)
		{
			render.RemoveAll((Action<Button> h) => h == r);
		}
		if (p != null)
		{
			press.RemoveAll((Action<Button> h) => h == p);
		}
		if (rl != null)
		{
			release.RemoveAll((Action<Button> h) => h == rl);
		}
		if (rOver != null)
		{
			rollOver.RemoveAll((Action<Button> h) => h == rOver);
		}
		if (rOut != null)
		{
			rollOut.RemoveAll((Action<Button> h) => h == rOut);
		}
		if (k != null)
		{
			keyPress.RemoveAll((Action<Button, int> h) => h == k);
		}
	}

	public void Call(Type type, Button target)
	{
		List<Action<Button>> list = null;
		switch (type)
		{
		case Type.LOAD:
			list = load;
			break;
		case Type.UNLOAD:
			list = unload;
			break;
		case Type.ENTERFRAME:
			list = enterFrame;
			break;
		case Type.UPDATE:
			list = update;
			break;
		case Type.RENDER:
			list = render;
			break;
		case Type.PRESS:
			list = press;
			break;
		case Type.RELEASE:
			list = release;
			break;
		case Type.ROLLOVER:
			list = rollOver;
			break;
		case Type.ROLLOUT:
			list = rollOut;
			break;
		}
		if (list != null)
		{
			list = new List<Action<Button>>(list);
			list.ForEach(delegate(Action<Button> h)
			{
				h(target);
			});
		}
	}

	public void CallKEYPRESS(Button target, int code)
	{
		List<Action<Button, int>> list = new List<Action<Button, int>>(keyPress);
		list.ForEach(delegate(Action<Button, int> h)
		{
			h(target, code);
		});
	}
}
