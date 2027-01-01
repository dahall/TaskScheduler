using Microsoft.Win32;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Drawing;
using System.Globalization;
using System.Reflection;

namespace System.Windows.Forms;

internal class ListViewEx : ListView
{
	private bool collapsible = false;
	private bool disposingImageList = false;
	private ListViewGroupCollectionEx groups;
	private ImageList imageListGroup;

	public ListViewEx() : base()
	{
	}

	[DefaultValue(false), Category("Behavior")]
	public bool CollapsibleGroups
	{
		get => collapsible;
		set
		{
			if (value != collapsible)
			{
				collapsible = value;
				SetAllGroupState(NativeMethods.ListViewGroupState.Collapsible | NativeMethods.ListViewGroupState.Normal, collapsible);
			}
		}
	}

	[DefaultValue(null), Category("Behavior")]
	public ContextMenuStrip ColumnContextMenuStrip { get; set; }

	[DefaultValue(null), Category("Behavior")]
	public ImageList GroupHeaderImageList
	{
		get => imageListGroup;
		set
		{
			if (imageListGroup != value)
			{
				if (imageListGroup != null)
				{
					imageListGroup.RecreateHandle -= GroupImageListRecreateHandle;
					imageListGroup.Disposed -= DetachImageList;
				}
				imageListGroup = value;
				if (value != null)
				{
					value.RecreateHandle += GroupImageListRecreateHandle;
					value.Disposed += DetachImageList;
				}
				GroupImageListRecreateHandle(imageListGroup, EventArgs.Empty);
				if (!disposingImageList)
					UpdateListViewItemsLocations();
			}
		}
	}

	[MergableProperty(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Category("Behavior"), Localizable(true), Editor(typeof(ListViewGroupCollectionExEditor), typeof(Drawing.Design.UITypeEditor))]
	public new ListViewGroupCollectionEx Groups
	{
		get
		{
			groups ??= new ListViewGroupCollectionEx(this);
			return groups;
		}
	}

	internal ListViewGroupCollection BaseGroups => base.Groups;

	internal IntPtr HeaderHandle => IsHandleCreated
				? NativeMethods.SendMessage(Handle, (uint)NativeMethods.ListViewMessage.GetHeader, IntPtr.Zero, IntPtr.Zero)
				: IntPtr.Zero;

	internal int GetGroupId(ListViewGroup group)
	{
		NativeMethods.LVGROUP mgroup = new(NativeMethods.ListViewGroupMask.GroupId);
		try
		{
			if (0 != SendMessage(NativeMethods.ListViewMessage.GetGroupInfoByIndex, base.Groups.IndexOf(group), mgroup))
				return mgroup.ID;
		}
		catch { }
		return -1;
	}

	internal NativeMethods.ListViewGroupState GetGroupState(ListViewGroup group, NativeMethods.ListViewGroupState stateMask = (NativeMethods.ListViewGroupState)0xFF) => (NativeMethods.ListViewGroupState)SendMessage(NativeMethods.ListViewMessage.GetGroupState, GetGroupId(group), new IntPtr((int)stateMask));

	internal void RecreateHandleInternal()
	{
		if (IsHandleCreated && StateImageList != null)
		{
			SendMessage(NativeMethods.ListViewMessage.Update, -1, IntPtr.Zero);
		}
		RecreateHandle();
	}

	internal void UpdateGroupNative(ListViewGroupEx group, bool invalidate = true)
	{
		using (NativeMethods.LVGROUP nGroup = new(group))
		{
			nGroup.SetState(NativeMethods.ListViewGroupState.Collapsible, collapsible);
			SendMessage(NativeMethods.ListViewMessage.SetGroupInfo, group.ID, nGroup);
		}
		if (invalidate)
			Invalidate();
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		if (groups != null)
		{
			for (int i = 0; i < groups.Count; i++)
				UpdateGroupNative(groups[i], false);
		}
	}

	private void WmReflectNotify(ref Message m)
	{
		NativeMethods.NMHDR nm = (NativeMethods.NMHDR)m.GetLParam(typeof(NativeMethods.NMHDR));
		if (nm.code == (int)NativeMethods.ListViewNotifications.ColumnDropDown)
		{
			NativeMethods.NMLISTVIEW nmlv = (NativeMethods.NMLISTVIEW)m.GetLParam(typeof(NativeMethods.NMLISTVIEW));
			int iCol = nmlv.iSubItem;
			NativeMethods.RECT rc = new();
			NativeMethods.SendMessage(HeaderHandle, (uint)NativeMethods.HeaderMessage.GetItemDropDownRect, (IntPtr)iCol, ref rc);
			rc = RectangleToClient(rc);
			if (ColumnContextMenuStrip != null)
			{
				ColumnContextMenuStrip.Tag = iCol;
				ColumnContextMenuStrip.Show(this, rc.X, rc.Bottom);
			}
		}
	}

	[Security.Permissions.SecurityPermission(Security.Permissions.SecurityAction.LinkDemand, Flags = Security.Permissions.SecurityPermissionFlag.UnmanagedCode)]
	protected override void WndProc(ref Message m)
	{
		switch (m.Msg)
		{
			case 0x7b: //WM_CONTEXTMENU
				{
					int lp = m.LParam.ToInt32();
					Point pt = new((lp << 16) >> 16, lp >> 16);
					pt = PointToClient(pt);
					IntPtr hHdr = HeaderHandle;
					NativeMethods.HDHITTESTINFO hti = new(pt);
					int item = NativeMethods.SendMessage(hHdr, NativeMethods.HeaderMessage.HitTest, 0, hti).ToInt32();
					if (item != -1)
					{
						ColumnContextMenuStrip?.Show(this, pt);
					}
				}
				break;

			case 0x204E: // WM_NOTIFY
				WmReflectNotify(ref m);
				break;
			case 0x0200: // WM_MOUSEMOVE
				return;
			case 0x0202: // WM_LBUTTONUP
			default:
				break;
		}
		try { base.WndProc(ref m); } catch (Exception ex) { Diagnostics.Debug.WriteLine($"ListViewEx WndProc Error: {m} - {ex}"); }
	}

	private void DetachImageList(object sender, EventArgs e)
	{
		disposingImageList = true;
		try
		{
			GroupHeaderImageList = null;
		}
		finally
		{
			disposingImageList = false;
		}
		UpdateListViewItemsLocations();
	}

	private void GroupImageListRecreateHandle(object sender, EventArgs e)
	{
		if (IsHandleCreated)
		{
			IntPtr lparam = (GroupHeaderImageList == null) ? IntPtr.Zero : GroupHeaderImageList.Handle;
			SendMessage(NativeMethods.ListViewMessage.SetImageList, 3, lparam);
		}
	}

	private int SendMessage(NativeMethods.ListViewMessage msg, int wParam, IntPtr lParam) => NativeMethods.SendMessage(Handle, (uint)msg, (IntPtr)wParam, lParam).ToInt32();

	private int SendMessage(NativeMethods.ListViewMessage msg, int wParam, NativeMethods.LVGROUP group) => NativeMethods.SendMessage(Handle, msg, wParam, group).ToInt32();

	private void SetAllGroupState(NativeMethods.ListViewGroupState state, bool on = true)
	{
		NativeMethods.LVGROUP group = new(NativeMethods.ListViewGroupMask.State);
		group.SetState(state, on);
		//group.Subtitle = "Dog";

		foreach (ListViewGroup g in BaseGroups)
			SendMessage(NativeMethods.ListViewMessage.SetGroupInfo, GetGroupId(g), group);

		using (NativeMethods.LVGROUP grp = new(NativeMethods.ListViewGroupMask.Subtitle))
		{
			int res = SendMessage(NativeMethods.ListViewMessage.GetGroupInfoByIndex, 0, grp);
			if (res >= 0)
				Diagnostics.Debug.WriteLine(grp.Subtitle);
		}

		RecreateHandle();
	}

	internal void SetGroupState(ListViewGroupEx group, NativeMethods.ListViewGroupState item, bool value)
	{
		NativeMethods.LVGROUP mgroup = new(NativeMethods.ListViewGroupMask.State);
		mgroup.SetState(item, value);
		SendMessage(NativeMethods.ListViewMessage.SetGroupInfo, GetGroupId(group), mgroup);
	}

	public void SetSortIcon(int columnIndex, SortOrder order)
	{
		IntPtr columnHeader = HeaderHandle;

		for (int columnNumber = 0; columnNumber <= Columns.Count - 1; columnNumber++)
		{
			// Get current listview column info
			NativeMethods.LVCOLUMN lvcol = new(NativeMethods.ListViewColumMask.Fmt);
			NativeMethods.SendMessage(Handle, NativeMethods.ListViewMessage.GetColumn, columnNumber, lvcol);

			// Get current header info
			NativeMethods.HDITEM hditem = new(NativeMethods.HeaderItemMask.Format | NativeMethods.HeaderItemMask.DISetItem);
			NativeMethods.SendMessage(columnHeader, NativeMethods.HeaderMessage.GetItem, columnNumber, hditem);

			// Update header with column info
			hditem.Format |= (NativeMethods.HeaderItemFormat)((uint)lvcol.Format & 0x1001803);
			if ((lvcol.Format & NativeMethods.ListViewColumnFormat.NoTitle) == 0)
				hditem.ShowText = true;

			// Set header image info
			hditem.ImageDisplay = !(order == SortOrder.None) && columnNumber == columnIndex
				? (order == SortOrder.Descending) ? NativeMethods.HeaderItemImageDisplay.DownArrow : NativeMethods.HeaderItemImageDisplay.UpArrow
				: NativeMethods.HeaderItemImageDisplay.None;

			// Update header
			NativeMethods.SendMessage(columnHeader, NativeMethods.HeaderMessage.SetItem, columnNumber, hditem);
		}
	}

	private void UpdateListViewItemsLocations()
	{
		if (!VirtualMode && IsHandleCreated && AutoArrange)
		{
			try
			{
				BeginUpdate();
				SendMessage(NativeMethods.ListViewMessage.Update, -1, IntPtr.Zero);
			}
			finally
			{
				EndUpdate();
			}
		}
	}
	public void SetExplorerTheme(bool on = true)
	{
		if (Environment.OSVersion.Version.Major > 5)
		{
			NativeMethods.SetWindowTheme(Handle, on ? "explorer" : null, null);
			SendMessage(NativeMethods.ListViewMessage.SetExtendedListViewStyle, (int)NativeMethods.ListViewStyleEx.DoubleBuffer, on ? (IntPtr)NativeMethods.ListViewStyleEx.DoubleBuffer : IntPtr.Zero);
		}
	}

	public IEnumerable<ListViewItem> EnumItems
	{
		get
		{
			foreach (ListViewItem item in Items)
				yield return item;
		}
	}

	public IEnumerable<ListViewGroup> EnumGroups
	{
		get
		{
			foreach (ListViewGroup item in Groups)
				yield return item;
		}
	}
}

[ListBindable(false)]
internal class ListViewGroupCollectionEx : IList<ListViewGroupEx>
{
	private readonly List<ListViewGroupEx> list = [];
	private readonly ListViewEx listView;

	internal ListViewGroupCollectionEx(ListViewEx listView)
		: base() => this.listView = listView;

	public int Count => list.Count;

	public bool IsReadOnly => false;

	public ListViewGroupEx this[int index]
	{
		get => list[index]; set => list[index] = value;
	}

	public ListViewGroupEx this[string key]
	{
		get
		{
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					if (string.Compare(key, this[i].Name, false, CultureInfo.CurrentUICulture) == 0)
					{
						return this[i];
					}
				}
			}
			return null;
		}
		set
		{
			int num = -1;
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					if (string.Compare(key, this[i].Name, false, CultureInfo.CurrentUICulture) == 0)
					{
						num = i;
						break;
					}
				}
				if (num != -1)
				{
					list[num] = value;
				}
			}
		}
	}

	public void Add(ListViewGroupEx item)
	{
		list.Add(item);
		listView.BaseGroups.Add(item.baseGroup);
	}

	public ListViewGroupEx Add(string header)
	{
		ListViewGroupEx ret = new(header);
		Add(ret);
		return ret;
	}

	public void AddRange(IEnumerable<ListViewGroupEx> items)
	{
		listView.BeginUpdate();
		foreach (ListViewGroupEx item in items)
			Add(item);
		listView.EndUpdate();
	}

	public void AddRange(IEnumerable<string> items)
	{
		listView.BeginUpdate();
		foreach (string item in items)
			Add(item);
		listView.EndUpdate();
	}

	public void Clear()
	{
		listView.BaseGroups.Clear();
		list.Clear();
	}

	public bool Contains(ListViewGroupEx item) => list.Contains(item);

	public void CopyTo(ListViewGroupEx[] array, int arrayIndex) => list.CopyTo(array, arrayIndex);

	public IEnumerator<ListViewGroupEx> GetEnumerator() => list.GetEnumerator();

	public int IndexOf(ListViewGroupEx item) => list.IndexOf(item);

	public void Insert(int index, ListViewGroupEx item)
	{
		list.Insert(index, item);
		listView.BaseGroups.Insert(index, item.baseGroup);
	}

	public bool Remove(ListViewGroupEx item)
	{
		listView.BaseGroups.Remove(item.baseGroup);
		return list.Remove(item);
	}

	public void RemoveAt(int index) => Remove(this[index]);

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

[Serializable, ToolboxItem(false), DesignTimeVisible(false), DefaultProperty("Header"), TypeConverter(typeof(ListViewGroupExConverter))]
internal class ListViewGroupEx
{
	internal ListViewGroup baseGroup;

	string footer, task, subtitle, descTop, descBottom;
	HorizontalAlignment footerAlign = HorizontalAlignment.Left;
	private int titleImageIndex;
	private bool? collapsed, hidden, noheader, focused, selected, collapsible, subseted, subsetlinkfocused;

	public ListViewGroupEx() => baseGroup = new ListViewGroup();

	public ListViewGroupEx(string header, HorizontalAlignment headerAlignment = HorizontalAlignment.Left, string key = null) => baseGroup = new ListViewGroup(key, header) { HeaderAlignment = headerAlignment };

	public bool Collapsed
	{
		get => GetState(NativeMethods.ListViewGroupState.Collapsed | NativeMethods.ListViewGroupState.Normal, ref collapsed); set => SetState(NativeMethods.ListViewGroupState.Collapsed | NativeMethods.ListViewGroupState.Normal, value, ref collapsed);
	}

	public bool Hidden
	{
		get => GetState(NativeMethods.ListViewGroupState.Hidden, ref hidden); set => SetState(NativeMethods.ListViewGroupState.Hidden, value, ref hidden);
	}

	public bool NoHeader
	{
		get => GetState(NativeMethods.ListViewGroupState.NoHeader, ref noheader); set => SetState(NativeMethods.ListViewGroupState.NoHeader, value, ref noheader);
	}

	public bool Collapsible
	{
		get => GetState(NativeMethods.ListViewGroupState.Collapsible, ref collapsible); set => SetState(NativeMethods.ListViewGroupState.Collapsible, value, ref collapsible);
	}

	public bool Focused
	{
		get => GetState(NativeMethods.ListViewGroupState.Focused, ref focused); set => SetState(NativeMethods.ListViewGroupState.Focused, value, ref focused);
	}

	public bool Selected
	{
		get => GetState(NativeMethods.ListViewGroupState.Selected, ref selected); set => SetState(NativeMethods.ListViewGroupState.Selected, value, ref selected);
	}

	public bool Subseted
	{
		get => GetState(NativeMethods.ListViewGroupState.Subseted, ref subseted); set => SetState(NativeMethods.ListViewGroupState.Subseted, value, ref subseted);
	}

	public bool SubsetLinkFocused
	{
		get => GetState(NativeMethods.ListViewGroupState.SubsetLinkFocused, ref subsetlinkfocused); set => SetState(NativeMethods.ListViewGroupState.SubsetLinkFocused, value, ref subsetlinkfocused);
	}

	private void SetState(NativeMethods.ListViewGroupState item, bool on, ref bool? localVar)
	{
		ListView?.SetGroupState(this, item, on);
		localVar = on;
	}

	private bool GetState(NativeMethods.ListViewGroupState item, ref bool? localVar)
	{
		if (ListView != null)
		{
			NativeMethods.ListViewGroupState s = ListView.GetGroupState(this, item);
			localVar = (s & item) != 0;
		}
		return localVar.GetValueOrDefault(false);
	}

	[DefaultValue(""), Category("Appearance")]
	public string DescriptionBottom
	{
		get => descBottom ?? string.Empty;
		set
		{
			if (descBottom != value)
			{
				descBottom = value;
				ListView?.UpdateGroupNative(this);
			}
		}
	}

	[DefaultValue(""), Category("Appearance")]
	public string DescriptionTop
	{
		get => descTop ?? string.Empty;
		set
		{
			if (descTop != value)
			{
				descTop = value;
				ListView?.UpdateGroupNative(this);
			}
		}
	}

	[DefaultValue(""), Category("Appearance")]
	public string Footer
	{
		get => footer ?? string.Empty;
		set
		{
			if (footer != value)
			{
				footer = value;
				ListView?.UpdateGroupNative(this);
			}
		}
	}

	[DefaultValue(0), Category("Appearance")]
	public HorizontalAlignment FooterAlignment
	{
		get => footerAlign;
		set
		{
			if (footerAlign != value)
			{
				footerAlign = value;
				ListView?.UpdateGroupNative(this);
			}
		}
	}

	[DefaultValue(""), Category("Appearance")]
	public string Header
	{
		get => baseGroup.Header; set => baseGroup.Header = value;
	}

	[DefaultValue(0), Category("Appearance")]
	public HorizontalAlignment HeaderAlignment
	{
		get => baseGroup.HeaderAlignment; set => baseGroup.HeaderAlignment = value;
	}

	internal int ID => baseGroup.ListView is not null and ListViewEx ? ((ListViewEx)baseGroup.ListView).GetGroupId(baseGroup) : 0;

	[Browsable(false)]
	public ListView.ListViewItemCollection Items => baseGroup.Items;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden), Browsable(false)]
	public ListViewEx ListView => baseGroup.ListView as ListViewEx;

	[DefaultValue(""), Category("Behavior"), Browsable(true)]
	public string Name
	{
		get => baseGroup.Name; set => baseGroup.Name = value;
	}

	[DefaultValue(""), Category("Appearance")]
	public string Subtitle
	{
		get => subtitle ?? string.Empty;
		set
		{
			if (subtitle != value)
			{
				subtitle = value;
				ListView?.UpdateGroupNative(this);
			}
		}
	}

	[Localizable(false), Bindable(true), TypeConverter(typeof(StringConverter)), Category("Data"), DefaultValue(null)]
	public object Tag
	{
		get => baseGroup.Tag; set => baseGroup.Tag = value;
	}

	[DefaultValue(""), Category("Appearance")]
	public string Task
	{
		get => task ?? string.Empty;
		set
		{
			if (task != value)
			{
				task = value;
				ListView?.UpdateGroupNative(this);
			}
		}
	}

	public int TitleImageIndex
	{
		get => titleImageIndex;
		set
		{
			if (titleImageIndex != value)
			{
				titleImageIndex = value;
				ListView?.UpdateGroupNative(this);
			}
		}
	}

	public static implicit operator ListViewGroup(ListViewGroupEx x) => x.baseGroup;

	internal void GetSetState(out NativeMethods.ListViewGroupState m, out NativeMethods.ListViewGroupState s)
	{
		m = s = NativeMethods.ListViewGroupState.Normal;
		if (collapsed.HasValue) { m |= NativeMethods.ListViewGroupState.Collapsed; if (collapsed.Value) s |= NativeMethods.ListViewGroupState.Collapsed; }
		if (collapsible.HasValue) { m |= NativeMethods.ListViewGroupState.Collapsible; if (collapsible.Value) s |= NativeMethods.ListViewGroupState.Collapsible; }
		if (focused.HasValue) { m |= NativeMethods.ListViewGroupState.Focused; if (focused.Value) s |= NativeMethods.ListViewGroupState.Focused; }
		if (hidden.HasValue) { m |= NativeMethods.ListViewGroupState.Hidden; if (hidden.Value) s |= NativeMethods.ListViewGroupState.Hidden; }
		if (noheader.HasValue) { m |= NativeMethods.ListViewGroupState.NoHeader; if (noheader.Value) s |= NativeMethods.ListViewGroupState.NoHeader; }
		if (selected.HasValue) { m |= NativeMethods.ListViewGroupState.Selected; if (selected.Value) s |= NativeMethods.ListViewGroupState.Selected; }
		if (subseted.HasValue) { m |= NativeMethods.ListViewGroupState.Subseted; if (subseted.Value) s |= NativeMethods.ListViewGroupState.Subseted; }
		if (subsetlinkfocused.HasValue) { m |= NativeMethods.ListViewGroupState.SubsetLinkFocused; if (subsetlinkfocused.Value) s |= NativeMethods.ListViewGroupState.SubsetLinkFocused; }
	}
}

internal class ListViewGroupCollectionExEditor(Type type) : CollectionEditor(type)
{
	// Fields
	private object editValue;

	public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
	{
		editValue = value;
		object obj2 = base.EditValue(context, provider, value);
		editValue = null;
		return obj2;
	}

	protected override object CreateInstance(Type itemType)
	{
		ListViewGroupEx group = (ListViewGroupEx)base.CreateInstance(itemType);
		group.Name = CreateListViewGroupName((ListViewGroupCollectionEx)editValue);
		return group;
	}

	private string CreateListViewGroupName(ListViewGroupCollectionEx lvgCollection)
	{
		string str = "ListViewGroupEx";
		if (GetService(typeof(INameCreationService)) is INameCreationService service && GetService(typeof(IContainer)) is IContainer container)
		{
			str = service.CreateName(container, typeof(ListViewGroupEx));
		}
		while (char.IsDigit(str[str.Length - 1]))
		{
			str = str.Substring(0, str.Length - 1);
		}
		int num = 1;
		string str2 = str + num.ToString(CultureInfo.CurrentUICulture);
		while (lvgCollection[str2] != null)
		{
			num++;
			str2 = str + num.ToString(CultureInfo.CurrentUICulture);
		}
		return str2;
	}
}

internal class ListViewGroupExConverter : TypeConverter
{
	public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string) && context != null && context.Instance is ListViewItem || base.CanConvertFrom(context, sourceType);

	public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string) && context != null && context.Instance is ListViewItem || base.CanConvertTo(context, destinationType);

	public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
	{
		if (value is string v)
		{
			string str = v.Trim();
			if (context != null && context.Instance != null)
			{
				if (context.Instance is ListViewItem instance && instance.ListView != null)
				{
					foreach (ListViewGroupEx group in ((ListViewEx)instance.ListView).Groups)
					{
						if (group.Header == str)
						{
							return group;
						}
					}
				}
			}
		}
		return value != null && !value.Equals("None") ? base.ConvertFrom(context, culture, value) : null;
	}

	public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
	{
		if (destinationType == null)
		{
			throw new ArgumentNullException(nameof(destinationType));
		}
		if (destinationType == typeof(InstanceDescriptor) && value is ListViewGroupEx)
		{
			ConstructorInfo constructor = typeof(ListViewGroupEx).GetConstructor(Type.EmptyTypes);
			if (constructor != null)
			{
				return new InstanceDescriptor(constructor, null, false);
			}
		}
		return destinationType == typeof(string) && value == null ? "None" : base.ConvertTo(context, culture, value, destinationType);
	}

	public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
	{
		if (context != null && context.Instance != null)
		{
			if (context.Instance is ListViewItem instance && instance.ListView != null)
			{
				ArrayList values = [.. instance.ListView.Groups, null];
				return new StandardValuesCollection(values);
			}
		}
		return null;
	}

	public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) => true;

	public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => true;
}