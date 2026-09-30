using System;

namespace SentinelAsset.App.ViewModels;

// Sol menüdeki bir satır: görünen başlık + tıklanınca açılacak sayfayı üreten kod.
public record NavItem(string Title, Func<ViewModelBase> CreatePage);
