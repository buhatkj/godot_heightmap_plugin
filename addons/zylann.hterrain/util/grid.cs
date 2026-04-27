using Godot;
using GodotArray = Godot.Collections.Array;

[Tool]
public static class HTGrid
{
	/// <summary>
	/// Performs a positive integer division rounded to upper (4/2 = 2, 5/3 = 2)
	/// </summary>
	public static int UpDiv(int a, int b)
	{
		if (a % b != 0)
		{
			return a / b + 1;
		}
		return a / b;
	}

	/// <summary>
	/// Creates a 2D array as an array of arrays.
	/// If v is provided, all cells will contain the same value.
	/// If v is a Callable, it will be executed to fill the grid cell per cell.
	/// </summary>
	public static GodotArray CreateGrid(int w, int h, Variant v = default)
	{
		bool isCreateFunc = v.VariantType == Variant.Type.Callable;
		var grid = new GodotArray();
		grid.Resize(h);
		for (int y = 0; y < grid.Count; y++)
		{
			var row = new GodotArray();
			row.Resize(w);
			if (isCreateFunc)
			{
				Callable createFunc = (Callable)v;
				for (int x = 0; x < row.Count; x++)
				{
					row[x] = createFunc.Call(x, y);
				}
			}
			else
			{
				for (int x = 0; x < row.Count; x++)
				{
					row[x] = v;
				}
			}
			grid[y] = row;
		}
		return grid;
	}

	/// <summary>
	/// Creates a 2D array that is a copy of another 2D array
	/// </summary>
	public static GodotArray CloneGrid(GodotArray otherGrid)
	{
		var grid = new GodotArray();
		grid.Resize(otherGrid.Count);
		for (int y = 0; y < grid.Count; y++)
		{
			var row = new GodotArray();
			var otherRow = (GodotArray)otherGrid[y];
			row.Resize(otherRow.Count);
			grid[y] = row;
			for (int x = 0; x < row.Count; x++)
			{
				row[x] = otherRow[x];
			}
		}
		return grid;
	}

	/// <summary>
	/// Resizes a 2D array and allows to set or call functions for each deleted and created cells.
	/// This is especially useful if cells contain objects and you don't want to lose existing data.
	/// </summary>
	public static void ResizeGrid(
		GodotArray grid,
		int newWidth,
		int newHeight,
		Variant createFunc = default,
		Variant deleteFunc = default
	)
	{
		// Check parameters
		System.Diagnostics.Debug.Assert(newWidth >= 0 && newHeight >= 0);
		System.Diagnostics.Debug.Assert(grid != null);
		bool hasDeleteFunc = deleteFunc.VariantType == Variant.Type.Callable;
		// `createFunc` can also be a default value
		bool isCreateFunc = createFunc.VariantType == Variant.Type.Callable;

		// Get old size (supposed to be rectangular!)
		int oldHeight = grid.Count;
		int oldWidth = 0;
		if (grid.Count != 0)
		{
			oldWidth = ((GodotArray)grid[0]).Count;
		}

		// Delete old rows
		if (newHeight < oldHeight)
		{
			if (hasDeleteFunc)
			{
				Callable delFunc = (Callable)deleteFunc;
				for (int y = newHeight; y < grid.Count; y++)
				{
					var row = (GodotArray)grid[y];
					for (int x = 0; x < row.Count; x++)
					{
						var elem = row[x];
						delFunc.Call(elem);
					}
				}
			}
			grid.Resize(newHeight);
		}

		// Delete old columns
		if (newWidth < oldWidth)
		{
			for (int y = 0; y < grid.Count; y++)
			{
				var row = (GodotArray)grid[y];
				if (hasDeleteFunc)
				{
					Callable delFunc = (Callable)deleteFunc;
					for (int x = newWidth; x < row.Count; x++)
					{
						var elem = row[x];
						delFunc.Call(elem);
					}
				}
				row.Resize(newWidth);
			}
		}

		// Create new columns
		if (newWidth > oldWidth)
		{
			for (int y = 0; y < grid.Count; y++)
			{
				var row = (GodotArray)grid[y];
				row.Resize(newWidth);
				if (isCreateFunc)
				{
					Callable createFuncCall = (Callable)createFunc;
					for (int x = oldWidth; x < newWidth; x++)
					{
						row[x] = createFuncCall.Call(x, y);
					}
				}
				else
				{
					for (int x = oldWidth; x < newWidth; x++)
					{
						row[x] = createFunc;
					}
				}
			}
		}

		// Create new rows
		if (newHeight > oldHeight)
		{
			grid.Resize(newHeight);
			for (int y = oldHeight; y < newHeight; y++)
			{
				var row = new GodotArray();
				row.Resize(newWidth);
				grid[y] = row;
				if (isCreateFunc)
				{
					Callable createFuncCall = (Callable)createFunc;
					for (int x = 0; x < newWidth; x++)
					{
						row[x] = createFuncCall.Call(x, y);
					}
				}
				else
				{
					for (int x = 0; x < newWidth; x++)
					{
						row[x] = createFunc;
					}
				}
			}
		}

		// Debug test check
		System.Diagnostics.Debug.Assert(grid.Count == newHeight);
		for (int y = 0; y < grid.Count; y++)
		{
			System.Diagnostics.Debug.Assert(((GodotArray)grid[y]).Count == newWidth);
		}
	}

	/// <summary>
	/// Retrieves the minimum and maximum values from a grid.
	/// Only works if elements are numbers.
	/// </summary>
	public static GodotArray GridMinMax(GodotArray grid)
	{
		if (grid.Count == 0 || ((GodotArray)grid[0]).Count == 0)
		{
			return new GodotArray { 0, 0 };
		}
		var vmin = ((GodotArray)grid[0])[0];
		var vmax = vmin;
		for (int y = 0; y < grid.Count; y++)
		{
			var row = (GodotArray)grid[y];
			for (int x = 0; x < row.Count; x++)
			{
				var v = row[x];
				if (v.AsDouble() > vmax.AsDouble())
				{
					vmax = v;
				}
				else if (v.AsDouble() < vmin.AsDouble())
				{
					vmin = v;
				}
			}
		}
		return new GodotArray { vmin, vmax };
	}

	/// <summary>
	/// Copies a sub-region of a grid as a new grid. No boundary check!
	/// </summary>
	public static GodotArray GridExtractArea(GodotArray srcGrid, int x0, int y0, int w, int h)
	{
		var dst = CreateGrid(w, h);
		for (int y = 0; y < h; y++)
		{
			var dstRow = (GodotArray)dst[y];
			var srcRow = (GodotArray)srcGrid[y0 + y];
			for (int x = 0; x < w; x++)
			{
				dstRow[x] = srcRow[x0 + x];
			}
		}
		return dst;
	}

	/// <summary>
	/// Extracts data and crops the result if the requested rect crosses the bounds
	/// </summary>
	public static GodotArray GridExtractAreaSafeCrop(GodotArray srcGrid, int x0, int y0, int w, int h)
	{
		// Return empty if completely out of bounds
		int gw = srcGrid.Count;
		if (gw == 0)
		{
			return new GodotArray();
		}
		int gh = ((GodotArray)srcGrid[0]).Count;
		if (x0 >= gw || y0 >= gh)
		{
			return new GodotArray();
		}

		// Crop min pos
		if (x0 < 0)
		{
			w += x0;
			x0 = 0;
		}
		if (y0 < 0)
		{
			h += y0;
			y0 = 0;
		}

		// Crop max pos
		if (x0 + w >= gw)
		{
			w = gw - x0;
		}
		if (y0 + h >= gh)
		{
			h = gh - y0;
		}

		return GridExtractArea(srcGrid, x0, y0, w, h);
	}

	/// <summary>
	/// Sets values from a grid inside another grid. No boundary check!
	/// </summary>
	public static void GridPaste(GodotArray srcGrid, GodotArray dstGrid, int x0, int y0)
	{
		for (int y = 0; y < srcGrid.Count; y++)
		{
			var srcRow = (GodotArray)srcGrid[y];
			var dstRow = (GodotArray)dstGrid[y0 + y];
			for (int x = 0; x < srcRow.Count; x++)
			{
				dstRow[x0 + x] = srcRow[x];
			}
		}
	}

	/// <summary>
	/// Tests if two grids are the same size and contain the same values
	/// </summary>
	public static bool GridEquals(GodotArray a, GodotArray b)
	{
		if (a.Count != b.Count)
		{
			return false;
		}
		for (int y = 0; y < a.Count; y++)
		{
			var aRow = (GodotArray)a[y];
			var bRow = (GodotArray)b[y];
			if (aRow.Count != bRow.Count)
			{
				return false;
			}
			for (int x = 0; x < bRow.Count; x++)
			{
				if (!aRow[x].Equals(bRow[x]))
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Gets a value from a grid with a default fallback for out-of-bounds access
	/// </summary>
	public static Variant GridGetOrDefault(GodotArray grid, int x, int y, Variant defval = default)
	{
		if (y >= 0 && y < grid.Count)
		{
			var row = (GodotArray)grid[y];
			if (x >= 0 && x < row.Count)
			{
				return row[x];
			}
		}
		return defval;
	}
}
