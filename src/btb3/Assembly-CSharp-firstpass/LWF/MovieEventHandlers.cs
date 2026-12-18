using System;
using System.Collections.Generic;

namespace LWF;

public class MovieEventHandlers
{
	public enum Type
	{
		LOAD,
		POSTLOAD,
		UNLOAD,
		ENTERFRAME,
		UPDATE,
		RENDER
	}

	private List<Action<Movie>> load;

	private List<Action<Movie>> postLoad;

	private List<Action<Movie>> unload;

	private List<Action<Movie>> enterFrame;

	private List<Action<Movie>> update;

	private List<Action<Movie>> render;

	private bool empty;

	public MovieEventHandlers()
	{
		load = new List<Action<Movie>>();
		postLoad = new List<Action<Movie>>();
		unload = new List<Action<Movie>>();
		enterFrame = new List<Action<Movie>>();
		update = new List<Action<Movie>>();
		render = new List<Action<Movie>>();
		empty = true;
	}

	public void Clear()
	{
		load.Clear();
		postLoad.Clear();
		unload.Clear();
		enterFrame.Clear();
		update.Clear();
		render.Clear();
		empty = true;
	}

	public void Clear(Type type)
	{
		switch (type)
		{
		case Type.LOAD:
			load.Clear();
			break;
		case Type.POSTLOAD:
			postLoad.Clear();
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
		}
		UpdateEmpty();
	}

	public void Add(MovieEventHandlers handlers)
	{
		if (handlers != null)
		{
			handlers.load.ForEach(delegate(Action<Movie> h)
			{
				load.Add(h);
			});
			handlers.postLoad.ForEach(delegate(Action<Movie> h)
			{
				postLoad.Add(h);
			});
			handlers.unload.ForEach(delegate(Action<Movie> h)
			{
				unload.Add(h);
			});
			handlers.enterFrame.ForEach(delegate(Action<Movie> h)
			{
				enterFrame.Add(h);
			});
			handlers.update.ForEach(delegate(Action<Movie> h)
			{
				update.Add(h);
			});
			handlers.render.ForEach(delegate(Action<Movie> h)
			{
				render.Add(h);
			});
			UpdateEmpty();
		}
	}

	public void Add(Action<Movie> l = null, Action<Movie> p = null, Action<Movie> u = null, Action<Movie> e = null, Action<Movie> up = null, Action<Movie> r = null)
	{
		if (l != null)
		{
			load.Add(l);
		}
		if (p != null)
		{
			postLoad.Add(p);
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
		UpdateEmpty();
	}

	public void Remove(Action<Movie> l = null, Action<Movie> p = null, Action<Movie> u = null, Action<Movie> e = null, Action<Movie> up = null, Action<Movie> r = null)
	{
		if (l != null)
		{
			load.RemoveAll((Action<Movie> h) => h == l);
		}
		if (p != null)
		{
			postLoad.RemoveAll((Action<Movie> h) => h == p);
		}
		if (u != null)
		{
			unload.RemoveAll((Action<Movie> h) => h == u);
		}
		if (e != null)
		{
			enterFrame.RemoveAll((Action<Movie> h) => h == e);
		}
		if (up != null)
		{
			update.RemoveAll((Action<Movie> h) => h == up);
		}
		if (r != null)
		{
			render.RemoveAll((Action<Movie> h) => h == r);
		}
		UpdateEmpty();
	}

	public void Call(Type type, Movie target)
	{
		List<Action<Movie>> list = null;
		switch (type)
		{
		case Type.LOAD:
			list = load;
			break;
		case Type.POSTLOAD:
			list = postLoad;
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
		}
		if (list != null)
		{
			list = new List<Action<Movie>>(list);
			list.ForEach(delegate(Action<Movie> h)
			{
				h(target);
			});
		}
	}

	private void UpdateEmpty()
	{
		empty = true;
		if (load.Count > 0)
		{
			empty = false;
		}
		else if (postLoad.Count > 0)
		{
			empty = false;
		}
		else if (unload.Count > 0)
		{
			empty = false;
		}
		else if (enterFrame.Count > 0)
		{
			empty = false;
		}
		else if (update.Count > 0)
		{
			empty = false;
		}
		else if (render.Count > 0)
		{
			empty = false;
		}
	}

	public bool Empty()
	{
		return empty;
	}
}
