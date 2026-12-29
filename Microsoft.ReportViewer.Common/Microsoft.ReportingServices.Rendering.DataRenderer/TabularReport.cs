using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.ReportingServices.Common;
using Microsoft.ReportingServices.Interfaces;
using Microsoft.ReportingServices.OnDemandReportRendering;

namespace Microsoft.ReportingServices.Rendering.DataRenderer
{
	internal sealed class TabularReportModel
	{
		internal List<TabularTable> Tables { get; } = new List<TabularTable>();
	}

	internal sealed class TabularTable
	{
		internal string Name { get; set; } = "Table";

		internal List<string> ColumnHeaders { get; } = new List<string>();

		internal List<TabularRow> Rows { get; } = new List<TabularRow>();

		internal Dictionary<TabularRowKey, TabularRowEntry> RowEntries { get; } = new Dictionary<TabularRowKey, TabularRowEntry>();

		internal HashSet<string> CapturedColumnHeaderPaths { get; } = new HashSet<string>();
	}

	internal sealed class TabularRowEntry
	{
		internal TabularRowKey Key { get; }

		internal TabularRow Row { get; }

		internal bool IsStatic { get; }

		internal TabularRowEntry(TabularRowKey key, TabularRow row, bool isStatic)
		{
			Key = key;
			Row = row;
			IsStatic = isStatic;
		}
	}

	internal readonly struct TabularRowKeyPart
	{
		internal int CellIndex { get; }

		internal int InstanceIndex { get; }

		internal TabularRowKeyPart(int cellIndex, int instanceIndex)
		{
			CellIndex = cellIndex;
			InstanceIndex = instanceIndex;
		}
	}

	internal sealed class TabularRowKey : IEquatable<TabularRowKey>, IComparable<TabularRowKey>
	{
		private readonly TabularRowKeyPart[] m_parts;

		internal TabularRowKey(TabularRowKeyPart[] parts)
		{
			m_parts = parts;
		}

		public bool Equals(TabularRowKey other)
		{
			if (other == null || m_parts.Length != other.m_parts.Length)
			{
				return false;
			}
			for (int i = 0; i < m_parts.Length; i++)
			{
				if (m_parts[i].CellIndex != other.m_parts[i].CellIndex || m_parts[i].InstanceIndex != other.m_parts[i].InstanceIndex)
				{
					return false;
				}
			}
			return true;
		}

		public override bool Equals(object obj)
		{
			return Equals(obj as TabularRowKey);
		}

		public override int GetHashCode()
		{
			var hash = new HashCode();
			for (int i = 0; i < m_parts.Length; i++)
			{
				hash.Add(m_parts[i].CellIndex);
				hash.Add(m_parts[i].InstanceIndex);
			}
			return hash.ToHashCode();
		}

		public int CompareTo(TabularRowKey other)
		{
			if (other == null)
			{
				return 1;
			}
			int count = Math.Min(m_parts.Length, other.m_parts.Length);
			for (int i = 0; i < count; i++)
			{
				int cell = m_parts[i].CellIndex.CompareTo(other.m_parts[i].CellIndex);
				if (cell != 0)
				{
					return cell;
				}
				int instance = m_parts[i].InstanceIndex.CompareTo(other.m_parts[i].InstanceIndex);
				if (instance != 0)
				{
					return instance;
				}
			}
			return m_parts.Length.CompareTo(other.m_parts.Length);
		}
	}

	internal sealed class TabularRow
	{
		internal List<TabularCell> Cells { get; } = new List<TabularCell>();
	}

	internal sealed class TabularCell
	{
		internal string Text { get; set; } = string.Empty;

		internal object Value { get; set; }

		internal int ColSpan { get; set; } = 1;

		internal int RowSpan { get; set; } = 1;

		internal bool IsHeader { get; set; }
	}

	internal sealed class TabularGrid
	{
		internal int ColumnCount { get; set; }

		internal List<TabularGridRow> Rows { get; } = new List<TabularGridRow>();

		internal List<TabularGridMerge> Merges { get; } = new List<TabularGridMerge>();
	}

	internal sealed class TabularGridRow
	{
		internal List<string> Cells { get; } = new List<string>();

		internal List<object> Values { get; } = new List<object>();
	}

	internal sealed class TabularGridMerge
	{
		internal int Row { get; set; }

		internal int Column { get; set; }

		internal int RowSpan { get; set; } = 1;

		internal int ColSpan { get; set; } = 1;
	}

	internal static class TabularGridBuilder
	{
		internal static TabularGrid Build(TabularTable table, bool repeatMergedCells)
		{
			int rows = table.Rows.Count;
			int columns = 0;
			foreach (TabularRow row in table.Rows)
			{
				int width = 0;
				foreach (TabularCell cell in row.Cells)
				{
					width += Math.Max(1, cell.ColSpan);
				}
				columns = Math.Max(columns, width);
			}
			columns = Math.Max(columns, table.ColumnHeaders.Count);
			var grid = new TabularGrid { ColumnCount = columns };
			if (rows == 0 && table.ColumnHeaders.Count == 0)
			{
				return grid;
			}
			var values = new string[rows, columns];
			var originalValues = new object[rows, columns];
			var occupied = new bool[rows, columns];
			for (int r = 0; r < rows; r++)
			{
				int cursor = 0;
				foreach (TabularCell cell in table.Rows[r].Cells)
				{
					while (cursor < columns && occupied[r, cursor])
					{
						cursor++;
					}
					if (cursor >= columns)
					{
						break;
					}
					int rowSpan = Math.Max(1, cell.RowSpan);
					int colSpan = Math.Max(1, cell.ColSpan);
					grid.Merges.Add(new TabularGridMerge { Row = r, Column = cursor, RowSpan = rowSpan, ColSpan = colSpan });
					for (int dr = 0; dr < rowSpan && r + dr < rows; dr++)
					{
						for (int dc = 0; dc < colSpan && cursor + dc < columns; dc++)
						{
							bool first = dr == 0 && dc == 0;
							values[r + dr, cursor + dc] = first ? cell.Text : (repeatMergedCells ? cell.Text : string.Empty);
							originalValues[r + dr, cursor + dc] = first ? cell.Value : (repeatMergedCells ? cell.Value : null);
							occupied[r + dr, cursor + dc] = true;
						}
					}
					cursor += colSpan;
				}
			}
			for (int r = 0; r < rows; r++)
			{
				var row = new TabularGridRow();
				for (int c = 0; c < columns; c++)
				{
					row.Cells.Add(values[r, c] ?? string.Empty);
					row.Values.Add(originalValues[r, c]);
				}
				grid.Rows.Add(row);
			}
			return grid;
		}
	}

	internal sealed class TabularReportExtractor : HandlerBase, IRenderPassHandler
	{
		private sealed class TablixFrame
		{
			internal TabularTable Table { get; }

			internal bool Capture { get; }

			internal TablixFrame(TabularTable table, bool capture)
			{
				Table = table;
				Capture = capture;
			}
		}

		private readonly TabularReportModel m_model = new TabularReportModel();
		private readonly Dictionary<Tablix, TabularTable> m_tablesByDefinition = new Dictionary<Tablix, TabularTable>(ReferenceEqualityComparer.Instance);
		private readonly Stack<TablixFrame> m_tables = new Stack<TablixFrame>();
		private readonly bool m_useFormattedValues;
		private bool m_renderData;
		private TabularRow m_currentRow;
		private TabularRowKey m_currentRowKey;
		private TabularCell m_currentCell;
		private bool m_insideColumnHeader;
		private bool m_insideRowHeader;
		private bool m_currentRowIsStatic;
		private string m_pendingColumnHeader;
		private string m_pendingColumnHeaderPath;

		internal TabularReportExtractor(bool useFormattedValues)
		{
			m_useFormattedValues = useFormattedValues;
		}

		internal static TabularReportModel Extract(Microsoft.ReportingServices.OnDemandReportRendering.Report report, bool useFormattedValues)
		{
			var extractor = new TabularReportExtractor(useFormattedValues);
			var walker = new ReportWalker(extractor, extractor, extractor, extractor, instanceWalk: true, walkTopLevelOnly: false);
			walker.WalkReport(report);
			extractor.FinalizeTables();
			return extractor.m_model;
		}

		public void OnRenderPassBegin(bool renderData)
		{
			m_renderData = renderData;
		}

		public override void OnTablixBegin(Tablix tablix, ref bool walkChildren, bool outputTablix)
		{
			base.OnTablixBegin(tablix, ref walkChildren, outputTablix);
			if (!m_tablesByDefinition.TryGetValue(tablix, out TabularTable table))
			{
				table = new TabularTable { Name = tablix.Name ?? "Table" };
				m_tablesByDefinition.Add(tablix, table);
				m_model.Tables.Add(table);
			}
			m_tables.Push(new TablixFrame(table, m_renderData && outputTablix));
		}

		public override void OnTablixEnd(Tablix tablix)
		{
			if (m_tables.Count > 0)
			{
				m_tables.Pop();
			}
		}

		public override void OnTablixMemberBegin(TablixMember tablixMember, ref bool walkThisMember, bool outputThisMember)
		{
			base.OnTablixMemberBegin(tablixMember, ref walkThisMember, outputThisMember);
			TablixFrame frame = m_tables.Count > 0 ? m_tables.Peek() : null;
			if (frame == null || !frame.Capture || !outputThisMember)
			{
				if (!tablixMember.IsColumn && tablixMember.Children == null)
				{
					m_currentRow = null;
					m_currentRowKey = null;
				}
				return;
			}
			if (!tablixMember.IsColumn && tablixMember.Children == null)
			{
				TabularRowKey key = BuildRowKey(tablixMember);
				m_currentRowIsStatic = tablixMember.IsStatic;
				if (frame.Table.RowEntries.ContainsKey(key))
				{
					m_currentRow = null;
					m_currentRowKey = null;
				}
				else
				{
					m_currentRow = new TabularRow();
					m_currentRowKey = key;
				}
			}
			if (tablixMember.IsColumn && tablixMember.TablixHeader != null)
			{
				if (!frame.Table.CapturedColumnHeaderPaths.Contains(tablixMember.DefinitionPath))
				{
					m_insideColumnHeader = true;
					m_pendingColumnHeader = null;
					m_pendingColumnHeaderPath = tablixMember.DefinitionPath;
				}
			}
			if (!tablixMember.IsColumn && tablixMember.TablixHeader != null)
			{
				m_insideRowHeader = true;
			}
		}

		public override void OnTablixMemberEnd(TablixMember tablixMember)
		{
			TablixFrame frame = m_tables.Count > 0 ? m_tables.Peek() : null;
			if (frame == null || !frame.Capture)
			{
				return;
			}
			if (tablixMember.IsColumn)
			{
				m_insideColumnHeader = false;
				m_pendingColumnHeader = null;
				m_pendingColumnHeaderPath = null;
			}
			if (!tablixMember.IsColumn && tablixMember.Children == null)
			{
				if (m_currentRow != null && m_currentRowKey != null && !frame.Table.RowEntries.ContainsKey(m_currentRowKey))
				{
					frame.Table.RowEntries.Add(m_currentRowKey, new TabularRowEntry(m_currentRowKey, m_currentRow, m_currentRowIsStatic));
				}
				m_currentRow = null;
				m_currentRowKey = null;
				m_insideRowHeader = false;
				m_currentRowIsStatic = false;
			}
		}

		public override void OnTablixCellBegin(TablixCell cell, ref bool walkCell)
		{
			base.OnTablixCellBegin(cell, ref walkCell);
			TablixFrame frame = m_tables.Count > 0 ? m_tables.Peek() : null;
			if (frame == null || !frame.Capture)
			{
				m_currentCell = null;
				return;
			}
			if (m_pendingColumnHeader != null && m_pendingColumnHeaderPath != null && !frame.Table.CapturedColumnHeaderPaths.Contains(m_pendingColumnHeaderPath))
			{
				frame.Table.ColumnHeaders.Add(m_pendingColumnHeader);
				frame.Table.CapturedColumnHeaderPaths.Add(m_pendingColumnHeaderPath);
				m_pendingColumnHeader = null;
				m_pendingColumnHeaderPath = null;
			}
			if (m_currentRow == null)
			{
				m_currentCell = null;
				return;
			}
			walkCell = true;
			m_currentCell = new TabularCell
			{
				ColSpan = Math.Max(1, cell.CellContents?.ColSpan ?? 1),
				RowSpan = Math.Max(1, cell.CellContents?.RowSpan ?? 1)
			};
		}

		public override void OnTablixCellEnd(TablixCell cell)
		{
			if (m_currentCell != null && m_currentRow != null)
			{
				m_currentRow.Cells.Add(m_currentCell);
			}
			m_currentCell = null;
		}

		public override void OnTextBoxBegin(TextBox textBox, bool output, ref bool walkTextBox)
		{
			TablixFrame frame = m_tables.Count > 0 ? m_tables.Peek() : null;
			if (frame == null || !frame.Capture)
			{
				return;
			}
			string text = output ? GetText(textBox) : string.Empty;
			object value = output ? GetValue(textBox) : null;
			if (m_currentCell != null)
			{
				if (m_currentCell.Text.Length > 0 && text.Length > 0)
				{
					m_currentCell.Text += " ";
				}
				m_currentCell.Text += text;
				if (m_currentCell.Value == null)
				{
					m_currentCell.Value = value;
				}
				walkTextBox = true;
			}
			else if (m_insideColumnHeader)
			{
				m_pendingColumnHeader = text;
				walkTextBox = true;
			}
			else if (m_insideRowHeader && m_currentRow != null)
			{
				m_currentRow.Cells.Add(new TabularCell { Text = text, Value = value, IsHeader = true });
				walkTextBox = true;
			}
		}

		public override void OnRectangleBegin(Rectangle rectangle, ref bool walkChildren)
		{
			base.OnRectangleBegin(rectangle, ref walkChildren);
			if (m_tables.Count == 0)
			{
				walkChildren = false;
			}
		}

		private static TabularRowKey BuildRowKey(TablixMember member)
		{
			var chain = new List<TablixMember>();
			for (TablixMember current = member; current != null; current = current.Parent)
			{
				chain.Add(current);
			}
			chain.Reverse();
			var parts = new TabularRowKeyPart[chain.Count];
			for (int i = 0; i < chain.Count; i++)
			{
				TablixMember current = chain[i];
				int instanceIndex = -1;
				if (!current.IsStatic && current.Instance is TablixDynamicMemberInstance dynamicInstance)
				{
					instanceIndex = dynamicInstance.GetInstanceIndex();
				}
				parts[i] = new TabularRowKeyPart(current.MemberCellIndex, instanceIndex);
			}
			return new TabularRowKey(parts);
		}

		private void FinalizeTables()
		{
			foreach (TabularTable table in m_model.Tables)
			{
				List<TabularRowEntry> entries = table.RowEntries.Values.OrderBy(entry => entry.Key).ToList();
				table.Rows.Clear();
				if (entries.Count > 0 && entries[0].IsStatic && table.ColumnHeaders.Count == 0)
				{
					foreach (TabularCell headerCell in entries[0].Row.Cells)
					{
						table.ColumnHeaders.Add(headerCell.Text);
					}
					entries.RemoveAt(0);
				}
				foreach (TabularRowEntry entry in entries)
				{
					table.Rows.Add(entry.Row);
				}
			}
		}

		private string GetText(TextBox textBox)
		{
			if (textBox.Instance is TextBoxInstance instance)
			{
				if (m_useFormattedValues)
				{
					return instance.Value ?? string.Empty;
				}
				object original = instance.OriginalValue;
				return original == null ? string.Empty : Convert.ToString(original, CultureInfo.InvariantCulture);
			}
			return string.Empty;
		}

		private object GetValue(TextBox textBox)
		{
			if (textBox.Instance is TextBoxInstance instance)
			{
				return m_useFormattedValues ? (object)instance.Value : instance.OriginalValue;
			}
			return null;
		}
	}

	internal sealed class Csv2Report : DataRendererBase
	{
		private string m_fieldDelimiter = ",";
		private string m_recordDelimiter = "\r\n";
		private string m_qualifier = "\"";
		private bool m_noHeader;
		private bool m_suppressLineBreaks;
		private bool m_useFormattedValues;
		private bool m_flattenMergedCells = true;
		private string m_fileExtension = "csv";
		private Encoding m_encoding = Encoding.UTF8;

		public override string LocalizedName => "CSV2";

		protected override void InternalRender(Microsoft.ReportingServices.OnDemandReportRendering.Report report, NameValueCollection reportServerParameters, NameValueCollection deviceInfo, NameValueCollection clientCapabilities, CreateAndRegisterStream createAndRegisterStream)
		{
			ParseDeviceInfo(deviceInfo);
			TabularReportModel model = TabularReportExtractor.Extract(report, m_useFormattedValues);
			Stream stream = createAndRegisterStream(report.Name, m_fileExtension, m_encoding, "text/csv", willSeek: false, StreamOper.CreateAndRegister);
			var visitor = new CsvVisitor(stream, m_fieldDelimiter, m_recordDelimiter, m_qualifier, m_suppressLineBreaks, m_encoding);
			if (model.Tables.Count > 0)
			{
				TabularTable table = model.Tables[0];
				TabularGrid grid = TabularGridBuilder.Build(table, m_flattenMergedCells);
				if (!m_noHeader && table.ColumnHeaders.Count > 0)
				{
					for (int c = 0; c < grid.ColumnCount; c++)
					{
						visitor.WriteValue(c < table.ColumnHeaders.Count ? table.ColumnHeaders[c] : string.Empty, excelMode: true);
					}
					visitor.EndRow();
				}
				foreach (TabularGridRow row in grid.Rows)
				{
					foreach (string value in row.Cells)
					{
						visitor.WriteValue(value, excelMode: true);
					}
					visitor.EndRow();
				}
			}
			stream.Flush();
		}

		private void ParseDeviceInfo(NameValueCollection deviceInfo)
		{
			if (deviceInfo == null) return;
			if (bool.TryParse(deviceInfo["NoHeader"], out bool noHeader)) m_noHeader = noHeader;
			if (bool.TryParse(deviceInfo["SuppressLineBreaks"], out bool suppress)) m_suppressLineBreaks = suppress;
			if (bool.TryParse(deviceInfo["UseFormattedValues"], out bool formatted)) m_useFormattedValues = formatted;
			if (bool.TryParse(deviceInfo["FlattenMergedCells"], out bool flatten)) m_flattenMergedCells = flatten;
			if (!string.IsNullOrEmpty(deviceInfo["FieldDelimiter"])) m_fieldDelimiter = deviceInfo["FieldDelimiter"];
			if (!string.IsNullOrEmpty(deviceInfo["RecordDelimiter"])) m_recordDelimiter = deviceInfo["RecordDelimiter"];
			if (!string.IsNullOrEmpty(deviceInfo["Qualifier"])) m_qualifier = deviceInfo["Qualifier"];
			if (!string.IsNullOrEmpty(deviceInfo["FileExtension"])) m_fileExtension = deviceInfo["FileExtension"];
			if (!string.IsNullOrEmpty(deviceInfo["Encoding"]))
			{
				try { m_encoding = Encoding.GetEncoding(deviceInfo["Encoding"]); } catch { }
			}
		}
	}

	internal sealed class ExcelTablesReport : DataRendererBase
	{
		private bool m_useFormattedValues;

		public override string LocalizedName => "EXCELTABLES";

		protected override void InternalRender(Microsoft.ReportingServices.OnDemandReportRendering.Report report, NameValueCollection reportServerParameters, NameValueCollection deviceInfo, NameValueCollection clientCapabilities, CreateAndRegisterStream createAndRegisterStream)
		{
			if (deviceInfo != null && bool.TryParse(deviceInfo["UseFormattedValues"], out bool formatted))
			{
				m_useFormattedValues = formatted;
			}
			TabularReportModel model = TabularReportExtractor.Extract(report, m_useFormattedValues);
			using var workbook = new XLWorkbook();
			var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			int tableIndex = 1;
			foreach (TabularTable table in model.Tables)
			{
				TabularGrid grid = TabularGridBuilder.Build(table, repeatMergedCells: true);
				string sheetName = BuildSheetName(table.Name, tableIndex++, usedNames);
				IXLWorksheet sheet = workbook.Worksheets.Add(sheetName);
				int rowIndex = 1;
				if (table.ColumnHeaders.Count > 0)
				{
					for (int c = 0; c < grid.ColumnCount; c++)
					{
						sheet.Cell(rowIndex, c + 1).Value = c < table.ColumnHeaders.Count ? table.ColumnHeaders[c] : string.Empty;
					}
					sheet.Row(rowIndex).Style.Font.Bold = true;
					rowIndex++;
				}
				int firstDataRow = rowIndex;
				foreach (TabularGridRow row in grid.Rows)
				{
					for (int c = 0; c < grid.ColumnCount; c++)
					{
						SetCellValue(sheet.Cell(rowIndex, c + 1), row.Values[c], row.Cells[c]);
					}
					rowIndex++;
				}
				foreach (TabularGridMerge merge in grid.Merges)
				{
					if (merge.RowSpan > 1 || merge.ColSpan > 1)
					{
						sheet.Range(firstDataRow + merge.Row, merge.Column + 1, firstDataRow + merge.Row + merge.RowSpan - 1, merge.Column + merge.ColSpan).Merge();
					}
				}
				if (grid.ColumnCount > 0)
				{
					sheet.Columns(1, grid.ColumnCount).AdjustToContents();
				}
			}
			if (workbook.Worksheets.Count == 0)
			{
				workbook.Worksheets.Add("Report");
			}
			Stream stream = createAndRegisterStream(report.Name, "xlsx", null, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", willSeek: false, StreamOper.CreateAndRegister);
			workbook.SaveAs(stream);
		}

		private static void SetCellValue(IXLCell cell, object value, string text)
		{
			switch (value)
			{
				case null: break;
				case string s: cell.Value = s; break;
				case int i: cell.Value = i; break;
				case long l: cell.Value = l; break;
				case double d: cell.Value = d; break;
				case float f: cell.Value = f; break;
				case decimal m: cell.Value = m; break;
				case bool b: cell.Value = b; break;
				case DateTime dt: cell.Value = dt; break;
				default: cell.Value = text; break;
			}
		}

		private static string BuildSheetName(string name, int index, HashSet<string> used)
		{
			string baseName = Regex.Replace(string.IsNullOrWhiteSpace(name) ? "Table" : name, @"[\[\]:*?/\\]", "_");
			if (baseName.Length > 31) baseName = baseName.Substring(0, 31);
			string candidate = baseName;
			int suffix = 1;
			while (used.Contains(candidate))
			{
				string tail = "_" + suffix++;
				int max = 31 - tail.Length;
				candidate = (baseName.Length > max ? baseName.Substring(0, max) : baseName) + tail;
			}
			used.Add(candidate);
			return candidate;
		}
	}
}
