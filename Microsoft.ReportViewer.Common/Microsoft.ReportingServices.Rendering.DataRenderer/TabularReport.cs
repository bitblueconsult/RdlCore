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

	internal sealed class TabularReportExtractor : HandlerBase
	{
		private readonly TabularReportModel m_model = new TabularReportModel();
		private readonly Stack<TabularTable> m_tables = new Stack<TabularTable>();
		private readonly bool m_useFormattedValues;
		private TabularRow m_currentRow;
		private TabularCell m_currentCell;
		private bool m_insideColumnHeader;
		private bool m_insideRowHeader;
		private bool m_currentRowIsStatic;
		private string m_pendingColumnHeader;

		internal TabularReportExtractor(bool useFormattedValues)
		{
			m_useFormattedValues = useFormattedValues;
		}

		internal static TabularReportModel Extract(Microsoft.ReportingServices.OnDemandReportRendering.Report report, bool useFormattedValues)
		{
			var extractor = new TabularReportExtractor(useFormattedValues);
			var walker = new ReportWalker(extractor, extractor, extractor, extractor, instanceWalk: true, walkTopLevelOnly: false);
			walker.WalkReport(report);
			return extractor.m_model;
		}

		public override void OnTablixBegin(Tablix tablix, ref bool walkChildren, bool outputTablix)
		{
			base.OnTablixBegin(tablix, ref walkChildren, outputTablix);
			var table = new TabularTable { Name = tablix.Name ?? "Table" };
			m_tables.Push(table);
			if (m_tables.Count == 1)
			{
				m_model.Tables.Add(table);
			}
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
			if (m_tables.Count == 0)
			{
				return;
			}
			if (!tablixMember.IsColumn && tablixMember.Children == null)
			{
				m_currentRow = new TabularRow();
				m_currentRowIsStatic = tablixMember.IsStatic;
				m_tables.Peek().Rows.Add(m_currentRow);
			}
			if (tablixMember.IsColumn && tablixMember.TablixHeader != null)
			{
				m_insideColumnHeader = true;
				m_pendingColumnHeader = null;
			}
			if (!tablixMember.IsColumn && tablixMember.TablixHeader != null)
			{
				m_insideRowHeader = true;
			}
		}

		public override void OnTablixMemberEnd(TablixMember tablixMember)
		{
			if (tablixMember.IsColumn)
			{
				m_insideColumnHeader = false;
				m_pendingColumnHeader = null;
			}
			if (!tablixMember.IsColumn && tablixMember.Children == null)
			{
				if (m_currentRowIsStatic && m_currentRow != null && m_tables.Count > 0)
				{
					TabularTable table = m_tables.Peek();
					if (table.Rows.Count == 1 && table.Rows[0] == m_currentRow && table.ColumnHeaders.Count == 0)
					{
						foreach (TabularCell headerCell in m_currentRow.Cells)
						{
							table.ColumnHeaders.Add(headerCell.Text);
						}
						table.Rows.Clear();
					}
				}
				m_currentRow = null;
				m_insideRowHeader = false;
				m_currentRowIsStatic = false;
			}
		}

		public override void OnTablixCellBegin(TablixCell cell, ref bool walkCell)
		{
			base.OnTablixCellBegin(cell, ref walkCell);
			if (m_tables.Count == 0)
			{
				return;
			}
			walkCell = true;
			m_currentCell = new TabularCell
			{
				ColSpan = Math.Max(1, cell.CellContents?.ColSpan ?? 1),
				RowSpan = Math.Max(1, cell.CellContents?.RowSpan ?? 1)
			};
			if (m_pendingColumnHeader != null)
			{
				m_tables.Peek().ColumnHeaders.Add(m_pendingColumnHeader);
				m_pendingColumnHeader = null;
			}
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
			if (m_tables.Count == 0)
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
			bool firstTable = true;
			foreach (TabularTable table in model.Tables)
			{
				TabularGrid grid = TabularGridBuilder.Build(table, m_flattenMergedCells);
				if (!firstTable)
				{
					visitor.EndRegion();
				}
				firstTable = false;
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
