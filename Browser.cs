// Neona Agent Browser Stage 6.3 - ONE WPF WINDOW, TEN persistent named WebView2 profiles.
// Only http://127.0.0.1:PORT/neona-shell-test/{service}/{role}, no live accounts.
// JSON line stdio protocol is internal to the test harness; NOT MCP or network exposed.
// The accepted Python SQLite ShellController + Stage5 Broker owns agent permissions.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using System.Text;

[assembly: System.Reflection.AssemblyVersion("2.0.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.0.1.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("2.0.1")]
[assembly: System.Reflection.AssemblyProduct("Neona Browser")]
public sealed partial class NeonaCommunicationHost
{
    // Оформление кнопок оболочки. Веб-страницы используют собственные стили.
    private sealed class NeonaButton617 : System.Windows.Controls.Button
    {
        private static readonly ControlTemplate Skin = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type Button}'>
 <Grid Margin='1' SnapsToDevicePixels='True'>
  <Border x:Name='Face' CornerRadius='5'>
   <Border.Background><LinearGradientBrush StartPoint='0,0.5' EndPoint='1,0.5'>
    <GradientStop Offset='0' Color='#4688da'/><GradientStop Offset='1' Color='#c94b94'/>
   </LinearGradientBrush></Border.Background>
  </Border>
  <Border x:Name='Shade' CornerRadius='5' Background='Transparent'/>
  <Border CornerRadius='5' BorderThickness='1.5' BorderBrush='{TemplateBinding BorderBrush}'/>
  <ContentPresenter x:Name='Label' ContentSource='Content' RecognizesAccessKey='True' Margin='{TemplateBinding Padding}' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}' TextElement.Foreground='White' TextElement.FontWeight='SemiBold'/>
 </Grid>
 <ControlTemplate.Triggers>
  <Trigger Property='IsMouseOver' Value='True'>
   <Setter TargetName='Face' Property='Background'><Setter.Value>
    <LinearGradientBrush StartPoint='0,0.5' EndPoint='1,0.5'><GradientStop Offset='0' Color='#c94b94'/><GradientStop Offset='1' Color='#4688da'/></LinearGradientBrush>
   </Setter.Value></Setter>
  </Trigger>
  <Trigger Property='Tag' Value='SiteRow618'>
   <Setter TargetName='Face' Property='Background' Value='{Binding Background, RelativeSource={RelativeSource TemplatedParent}}'/>
  </Trigger>
  <MultiTrigger>
   <MultiTrigger.Conditions><Condition Property='Tag' Value='SiteRow618'/><Condition Property='IsMouseOver' Value='True'/></MultiTrigger.Conditions>
   <Setter TargetName='Shade' Property='Background' Value='#224688DA'/>
  </MultiTrigger>
  <Trigger Property='IsPressed' Value='True'><Setter TargetName='Shade' Property='Background' Value='#38000000'/></Trigger>
  <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Face' Property='Background' Value='#34445A'/><Setter TargetName='Label' Property='Opacity' Value='0.64'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");
        public NeonaButton617(){
            Template=Skin;
            BorderBrush=Brushes.Transparent;
            Foreground=Brushes.White;
            VerticalContentAlignment=VerticalAlignment.Center;
        }
    }

    private static readonly string[] Services={"max","telegram","whatsapp","vk","instagram"};
    private static readonly string[] Roles={"work","personal"};
    private readonly Dictionary<string,WebView2> views=new Dictionary<string,WebView2>();
    private readonly Dictionary<string,Border> frames=new Dictionary<string,Border>();
    private readonly Dictionary<string,TextBlock> indicators=new Dictionary<string,TextBlock>();
    private readonly Dictionary<string,string> urls=new Dictionary<string,string>();
    private readonly Dictionary<string,int> navCounts=new Dictionary<string,int>();
    // Навигационная диагностика слотов «Связь»: только хосты, без URL-параметров и токенов.
    private readonly Dictionary<string,string> workingNavStatus=new Dictionary<string,string>();
    private readonly Dictionary<string,string> workingPopupHost=new Dictionary<string,string>();
    private readonly Dictionary<string,HashSet<string>> workingFrameHosts=new Dictionary<string,HashSet<string>>();

    private readonly JavaScriptSerializer json=new JavaScriptSerializer();
    private readonly string root, baseUrl;
    private readonly bool working;
    private readonly HashSet<string> workingStarted=new HashSet<string>();
    private sealed class PublicAgentTab
    {
        public string Key,Id,Workspace,Url,State,OwnerTitle,PreviousGroup;
        public Task Initialization;
        public int Navigations;
        public bool Manual,LinkChild,OwnerPersistent,PopupPending,PopupBlankAllowed;
        public bool AgentTemporary692;
        public DateTime PopupDeadline;
        public ulong NavigationId;
        public string Nav619="none", Error619, LastError619, Evidence619;
        public int Http619;
        public bool ErrorPage619;
        public string ManualProfile,GrantedActor,GrantedUrl;
        public long NavigationEpoch,GrantedEpoch,LocalGrantEpoch;
        public WebView2 View;
        public Border Frame;
    }
    private readonly Dictionary<string,PublicAgentTab> publicAgentTabs=new Dictionary<string,PublicAgentTab>();
    private sealed class AgentWorkspace {
        public string Id {get;set;}
        public string Label {get;set;}
        public string Chat,SelectedId,RestoreSelectionUrl;
        public readonly HashSet<string> Operations=new HashSet<string>(StringComparer.Ordinal);
        public bool Closed,Busy;
        public readonly List<string> SavedUrls=new List<string>();
    }
    private readonly Dictionary<string,AgentWorkspace> agentWorkspaces=new Dictionary<string,AgentWorkspace>();
    private string activeWorkspace="";
    private ScrollViewer groupListScroll;
    private readonly Dictionary<string,bool> groupExpansion=new Dictionary<string,bool>();
    private readonly Dictionary<string,Button> groupTabRows=new Dictionary<string,Button>();
    private Button returnMoveButton;
    private TextBlock moveConfirmation;
    private StackPanel workspaceGroupsList,moveTargets;
    private string editingWorkspace,menuWorkspace,moveTabId;
    private Button historyBack,historyForward,historyReload,moveTabButton,copyTabButton;
    private bool copyTargetMode;
    private readonly HashSet<string> copiesInProgress=new HashSet<string>();
    private StackPanel workspaceTabStrip;
    private ScrollViewer workspaceTabScroll;
    private TextBox ownerAddress;
    private ComboBox ownerHandoffTarget;
    private TextBlock ownerAddressStatus;
    private string workspaceTabsPath;
    private bool workspaceTabsReady;
    private TextBox workspaceNameEditor;
    private TextBlock workspaceNameStatus;
    private string workspaceLabelPath;
    private bool workspaceLabelsReady;
    private double lastRenameMs;
    private const string OwnerWorkspace="owner";
    private static readonly string[] PublicAgentSites={"https://example.org/","https://example.com/"};
    private static readonly string[] PublicAgentLabels={"Neona AI","Neona FM","SPB Offline","Не на диете","ProPhotoLab"};
    private bool brokerBound;
    private const int BrokerProtocol=5;
    private sealed class CrossGrant { public string Id,Actor,Target,Tab,Op; }
    private readonly Dictionary<string,CrossGrant> crossGrants=new Dictionary<string,CrossGrant>();
    private readonly Dictionary<string,string> agentSelections=new Dictionary<string,string>();
    // Protocol 4: private inherited broker pipe; dispatcher-owned per-tab queues.
    private readonly Dictionary<string,string> agentSeen=new Dictionary<string,string>();
    private readonly Dictionary<string,Queue<AgentJob>> agentQueues=new Dictionary<string,Queue<AgentJob>>();
    private readonly HashSet<string> agentRunning=new HashSet<string>();
    private readonly HashSet<string> agentQuarantined=new HashSet<string>();
    private readonly bool agentParallelTest;
    private readonly bool readonlyConnector,backgroundUiTest,linkUiTest,ownerAcceptance;
    private const string OwnerWebProfile="neona-owner-web-v1";
    // Each named group has a stable independent persistent WebView2 data profile.
    // The ungrouped owner tray retains the pre-existing owner profile.
    private static string OwnerGroupProfile(string group){
        if(group==OwnerWorkspace)return OwnerWebProfile;
        if(!ValidAgentId(group))throw new InvalidOperationException("Invalid group identifier");
        return "neona-group-"+group;
    }
    private CoreWebView2Environment ownerWebEnvironment;
    private string ownerManifestPath,lastOwnerGroup=OwnerWorkspace;
    private readonly Dictionary<string,int> ownerDiagnostics=new Dictionary<string,int>();
    private int fixturePopupRequests,fixturePopupGestures,fixturePopupRejected;
    private bool fixtureLinksConsumed;
    private readonly HashSet<string> linkOpening=new HashSet<string>();
    private PublicAgentTab draggedTab,armedDragTab;
    private bool armedFromBrowserStrip,draggedFromBrowserStrip;
    private Point ownerDragStart;
    private FrameworkElement dragHighlight;
    private bool releasingDrag;
    private ScrollViewer moveTargetScroll;
    private readonly Dictionary<string,FrameworkElement> dropRows=new Dictionary<string,FrameworkElement>();
    private readonly Dictionary<string,FrameworkElement> groupDropSurfaces=new Dictionary<string,FrameworkElement>();
    private int backgroundReadBusy;
    private bool backgroundReadConsumed,backgroundDropConsumed;
    private const string ReadonlyGroup="00000000000000000000000000000001";
    private bool readonlyReady;
    private sealed class AgentJob {
        public string Id, Op, Key, Url, Workspace, TabId, Actor;
        public CrossGrant Grant;
        public bool ManualRead;
        public long ManualEpoch;
    }
    private const string AgentPublicUrl="https://example.org/";
    private readonly string generation=Guid.NewGuid().ToString("N");
    private readonly object outputLock=new object();
    private Window window;
    private Grid display;
    private TextBlock summary;
    private bool ready=false, refreshing=false;
    // The stdin reader observes stopping; all other shutdown state is dispatcher-owned.
    private volatile bool stopping=false;
    private int activeUiWork=0, shutdownDisposeFailures=0;
    private bool closeQueued=false, shutdownDisposalStarted=false, shutdownDisposalCompleted=false;
    private DispatcherTimer markerTimer;
    private string selected="telegram:work";

    // Этап 6.4: ChatPins — native WPF panel, NOT a second window/database.
    // The existing Python neona.pins dispatch is the sole source of truth.
    private ColumnDefinition pinsColumn;
    private Border nativePinsPanel;
    private ListBox pinsList;
    private TextBox editPinTitle, editPinNote, pinSearch;
    private readonly Dictionary<string,string> pinsFolders=new Dictionary<string,string>();
    private readonly List<string> pinOrder=new List<string>();
    private Button savePinEdit, openPinButton;
    private TextBlock pinsFeedback;
    private Button pinsToggle;
    private bool pinsShown=false, pinsRendering=false;
    private readonly Dictionary<string,Dictionary<string,object>> pinsItems=
        new Dictionary<string,Dictionary<string,object>>();
    private int pinsRevision=0;
    private string selectedPin="";
    private readonly WebView2 chatMock=new WebView2();
    private Border chatFrame;
    private bool chatInitialized=false;
    private string chatSlug="synthetic-main";
    private int chatNavigationCount=0;
    private readonly string chatProfile="neona-local-chatgpt-test";

    // Этап 6.5: native WPF planner; data remains in accepted Stage4
    // pinger.sqlite3, managed only by neona.pinger_queue/worker/schedule.
    private Border nativePlannerPanel;
    private Button plannerToggle,plannerSaveButton,plannerManualButton,
                   plannerToggleTaskButton,plannerTickButton;
    private ListBox plannerList;
    private TextBox plannerName,plannerTimes,plannerExtras,plannerTemplate;
    private ComboBox plannerMode;
    private CheckBox plannerEnabled;
    private TextBlock plannerStatus,plannerFeedback;
    private readonly Dictionary<string,Dictionary<string,object>> plannerTasks=
        new Dictionary<string,Dictionary<string,object>>();
    private readonly List<string> plannerOrder=new List<string>();
    private string selectedTask="";
    private bool plannerShown=false,plannerRendering=false;
    private int plannerRevision=0;

    // 6.6: ONLY manually-created, recognized localhost REGULAR test tabs.
    // These are NOT communication pins, ChatPins, current or leased tabs.
    // No implicit/automatic sleep. Never Dispose/Close/Reload to save RAM.
    private sealed class RegularTab
    {
        public string Key,Url,Profile,Identity;
        public WebView2 View;
        public Border Frame;
        public int Navigations;
        public bool Sleeping, Busy, Leased, Indeterminate, Unknown, Pinned;
        public bool SafeFixture;
        public bool Transition;
        // Test-only deterministic async preflight barrier, never used for real pages.
        public TaskCompletionSource<bool> TestPreflightGate;
        public bool TestPreflightWaiting;
        public string TestPreflightOutcome="";
        public int SuspendApiCalls;
    }
    private readonly Dictionary<string,RegularTab> regularTabs=
        new Dictionary<string,RegularTab>();
    private string currentRegular="";
    private CoreWebView2Environment sharedEnvironment;
    private Button regularOpenOne, regularOpenTwo, regularSleep, regularWake;
    private TextBlock regularMessage;



    public NeonaCommunicationHost(string rootFolder,string origin,bool working=false,bool parallelTest=false,bool readonlyMode=false,bool backgroundTest=false,bool linkTest=false,bool ownerTest=false)
    {
        this.working=working;
        this.agentParallelTest=parallelTest;
        this.readonlyConnector=readonlyMode;
        this.backgroundUiTest=backgroundTest;
        this.linkUiTest=linkTest;
        this.ownerAcceptance=ownerTest;
                agentWorkspaces.Add(OwnerWorkspace,new AgentWorkspace{Id=OwnerWorkspace,Label="\u0411\u0440\u0430\u0443\u0437\u0435\u0440 \u00b7 \u0431\u0435\u0437 \u0433\u0440\u0443\u043f\u043f\u044b"});
        Uri address=new Uri(origin,UriKind.Absolute);
        if(address.Scheme!="http" || address.Host!="127.0.0.1" ||
           address.UserInfo.Length!=0 || address.Port<1 ||
           address.AbsolutePath!="/" || address.Query!="" || address.Fragment!="")
            throw new ArgumentException("Only a local 127.0.0.1 root origin is allowed");
        this.root=Path.GetFullPath(rootFolder);
        this.baseUrl=address.AbsoluteUri;
        foreach(string service in Services)
        foreach(string role in Roles)
        {
            string key=service+":"+role;
            urls[key]=working ? WorkingStartUrl(service) : new Uri(address,"neona-shell-test/"+service+"/"+role).AbsoluteUri;
            navCounts[key]=0;
        }
    }

    private string TabId(string key)
    {
        return "wv2-"+generation+"-"+key;
    }

    private bool AllowedUrl(string key,string url)
    {
        if(working)return WorkingUrlAllowed(key,url);
        string expected=urls[key];
        return String.Equals(url,expected,StringComparison.Ordinal) ||
               String.Equals(url,expected+"/login",StringComparison.Ordinal);
    }

    private void Emit(object value)
    {
        lock(outputLock)
        {
            Console.Out.WriteLine(json.Serialize(value));
            Console.Out.Flush();
        }
    }

    private TextBlock Text(string label,int size,Brush color,bool bold=false)
    {
        TextBlock t=new TextBlock {
            Text=label,FontFamily=new FontFamily("Segoe UI"),
            FontSize=size,Foreground=color,TextWrapping=TextWrapping.Wrap
        };
        if(bold)t.FontWeight=FontWeights.SemiBold;
        return t;
    }

    private string ServiceName(string service)
    {
        if(service=="max")return "MAX";
        if(service=="telegram")return "Telegram";
        if(service=="whatsapp")return "WhatsApp";
        if(service=="vk")return "ВКонтакте";
        if(service=="instagram")return "Instagram";
        return "Неизвестный сервис";
    }

    // Значки сервисов в шапках карточек. Векторная сетка 24 × 24.
    private FrameworkElement ServiceIcon621(string key)
    {
        var g=new DrawingGroup();
        using(var dc=g.Open()){
            var rect=new Rect(0,0,24,24);
            dc.DrawRectangle(Brushes.Transparent,null,rect);
            var w=Brushes.White;
            var center=new Point(12,12);
            if(key=="telegram"){
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(38,165,228)),null,center,12,12);
                dc.DrawGeometry(w,null,Geometry.Parse("M4 11.6 L18.6 6 Q20 5.5 19.6 7 L17.5 18 Q17.2 19.4 15.9 18.6 L10.8 15 Q10 14.5 11 13.6 L16 9 Q16.4 8.5 15.6 8.9 L8.6 13.5 L4 12.3 Q3.3 12 4 11.6 Z"));
            }else if(key=="vk"){
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(0,119,255)),null,rect,7,7);
                dc.DrawGeometry(w,null,Geometry.Parse("M2.8 6.7 H6 C6.3 11 8.1 14 10.3 14.5 V6.7 H13.4 V11.2 C15.6 11 17.3 8.6 18 6.7 H21 C20.4 9.3 18.6 11.4 17 12.3 C19 13 21 15.6 21.6 18 H18.2 C17.5 16 15.6 14 13.4 13.8 V18 C6.8 18 3.2 13.6 2.8 6.7 Z"));
            }else if(key=="instagram"){
                var b=new LinearGradientBrush{StartPoint=new Point(.1,1),EndPoint=new Point(.85,0)};
                b.GradientStops.Add(new GradientStop(Color.FromRgb(255,199,62),0));
                b.GradientStops.Add(new GradientStop(Color.FromRgb(246,33,96),.48));
                b.GradientStops.Add(new GradientStop(Color.FromRgb(132,53,238),1));
                dc.DrawRoundedRectangle(b,null,rect,7,7);
                var p=new Pen(w,2);
                dc.DrawRoundedRectangle(null,p,new Rect(4,4,16,16),5,5);
                dc.DrawEllipse(null,p,center,3.8,3.8);
                dc.DrawEllipse(w,null,new Point(17,7),1.2,1.2);
            }else if(key=="whatsapp"){
                dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(28,192,87)),new Pen(w,1.7),Geometry.Parse("M1.5 22.4 L3 17 A10.5 10.5 0 1 1 7 21 Z"));
                dc.DrawGeometry(w,null,Geometry.Parse("M7 6.5 Q9 5 9.6 7 L10.6 9 Q11 9.8 9.5 11 Q11 13.7 13.6 14.4 L15 12.9 L18.3 14.4 Q19 17 16 17.8 C12 19 3 10 7 6.5 Z"));
            }else if(key=="max"){
                dc.DrawRoundedRectangle(new LinearGradientBrush(Color.FromRgb(0,204,255),Color.FromRgb(99,38,255),55),null,rect,7,7);
                dc.DrawGeometry(w,null,Geometry.Parse("M4 20 Q5 18 4 14 A8.4 8.4 0 1 1 8 19 Q6 20.5 4 20 Z M8 16 Q9 16 10 15.5 A4.6 4.6 0 1 0 7.7 13 Q8 15 8 16 Z"));
            }
        }
        g.Freeze();
        return new System.Windows.Controls.Image{Source=new DrawingImage(g),Width=18,Height=18,Margin=new Thickness(0,0,7,0),IsHitTestVisible=false,VerticalAlignment=VerticalAlignment.Center};
    }
    private Brush White {get{return new SolidColorBrush(Color.FromRgb(235,243,255));}}
    private Brush Muted {get{return new SolidColorBrush(Color.FromRgb(158,174,197));}}
    private Brush Surface {get{return new SolidColorBrush(Color.FromRgb(26,39,58));}}
    private Brush Accent {get{return new SolidColorBrush(Color.FromRgb(82,177,242));}}

    private void Build()
    {
        window=new Window {
            Title=working ? "Neona Browser" : "Neona Browser (локальный тест)",
            Width=1390,Height=790,MinWidth=980,MinHeight=540,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,
            Background=new SolidColorBrush(Color.FromRgb(14,22,34))
        };
        if(readonlyConnector){
            // The background host has no activating surface, no taskbar entry
            // and no visible overlay, including during WebView2 initialization.
            window.ShowActivated=false;window.ShowInTaskbar=false;
            window.Opacity=0;window.IsHitTestVisible=false;window.Focusable=false;
            System.Windows.Input.KeyboardNavigation.SetTabNavigation(window,System.Windows.Input.KeyboardNavigationMode.None);
            window.WindowStartupLocation=WindowStartupLocation.Manual;
            window.Left=SystemParameters.VirtualScreenLeft-window.Width-2048;
            window.Top=SystemParameters.VirtualScreenTop-window.Height-2048;
            window.SourceInitialized+=(o,e)=>{
                var source=System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(window).Handle);
                if(source==null)throw new InvalidOperationException();
                var style=GetWindowLongPtr(source.Handle,-20).ToInt64();
                SetWindowLongPtr(source.Handle,-20,new IntPtr(style|0x08000000L|0x00000080L));
                if((GetWindowLongPtr(source.Handle,-20).ToInt64()&0x08000000L)==0)throw new InvalidOperationException();
                source.AddHook(BackgroundWindowMessage);
            };
        }
        window.Activated+=(o,e)=>TracePhase("window_activated");
        window.Deactivated+=(o,e)=>TracePhase("window_deactivated");
        Grid main=new Grid();
        main.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(305)});
        pinsColumn=new ColumnDefinition{Width=new GridLength(0)};
        main.ColumnDefinitions.Add(pinsColumn);
        main.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});

        DockPanel sidebar=new DockPanel {Background=Surface};
        Grid.SetColumn(sidebar,0);
        main.Children.Add(sidebar);

        StackPanel heading=new StackPanel {Margin=new Thickness(20,21,18,8)};
        // Логотип в заголовке боковой панели
          var brand625=new StackPanel{Orientation=Orientation.Horizontal};
          using(var stream625=typeof(NeonaCommunicationHost).Assembly.GetManifestResourceStream("Brand625.png")){
              var bitmap625=System.Windows.Media.Imaging.BitmapFrame.Create(stream625,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
              bitmap625.Freeze();
              var logo625=new System.Windows.Controls.Image{Source=bitmap625,Width=28,Height=28,Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center};
              System.Windows.Media.RenderOptions.SetBitmapScalingMode(logo625,System.Windows.Media.BitmapScalingMode.HighQuality);
              brand625.Children.Add(logo625);
          }
          var name625=Text("NEONA",23,Accent,true);
          name625.VerticalAlignment=VerticalAlignment.Center;
          brand625.Children.Add(name625);
          heading.Children.Add(brand625);if(working&&!readonlyConnector&&!agentParallelTest&&!ownerAcceptance)new TunnelPanel(window,brand625);

        if(!working)
        {
        pinsToggle=new NeonaButton617{
            Content="Показать ChatPins",Padding=new Thickness(10,8,10,8),
            Margin=new Thickness(0,12,0,0),Foreground=White,
            Background=new SolidColorBrush(Color.FromRgb(55,83,115)),
            BorderThickness=new Thickness(0)
        };
        pinsToggle.Click+=(sender,args)=>TogglePins();
        heading.Children.Add(pinsToggle);
        plannerToggle=new NeonaButton617{
            Content="Показать планировщик",Padding=new Thickness(10,8,10,8),
            Margin=new Thickness(0,8,0,0),Foreground=White,
            Background=new SolidColorBrush(Color.FromRgb(55,83,115)),
            BorderThickness=new Thickness(0)
        };
        plannerToggle.Click+=(sender,args)=>TogglePlanner();
        heading.Children.Add(plannerToggle);
        Button mockChatButton=new NeonaButton617 {
            Content="Локальный макет ChatGPT",Padding=new Thickness(10,8,10,8),
            Margin=new Thickness(0,8,0,0),Foreground=White,
            Background=new SolidColorBrush(Color.FromRgb(55,83,115)),
            BorderThickness=new Thickness(0)
        };
        mockChatButton.Click+=(sender,args)=>ShowChatMock();
        heading.Children.Add(mockChatButton);
        heading.Children.Add(Text("Обычные вкладки · синтетический тест",11,Muted));
        regularOpenOne=new NeonaButton617 {
            Content="Тестовая вкладка A",Padding=new Thickness(9,6,9,6),
            Margin=new Thickness(0,5,0,0),Foreground=White,
            Background=new SolidColorBrush(Color.FromRgb(55,83,115)),
            BorderThickness=new Thickness(0)
        };
        regularOpenOne.Click+=async (sender,args)=>await RunUiWork(async ()=>{
            try{await ActivateRegular("one");}
            catch(Exception ex){if(regularMessage!=null)regularMessage.Text=ex.Message;}
        });
        heading.Children.Add(regularOpenOne);
        regularOpenTwo=new NeonaButton617 {
            Content="Тестовая вкладка B",Padding=new Thickness(9,6,9,6),
            Margin=new Thickness(0,5,0,0),Foreground=White,
            Background=new SolidColorBrush(Color.FromRgb(55,83,115)),
            BorderThickness=new Thickness(0)
        };
        regularOpenTwo.Click+=async (sender,args)=>await RunUiWork(async ()=>{
            try{await ActivateRegular("two");}
            catch(Exception ex){if(regularMessage!=null)regularMessage.Text=ex.Message;}
        });
        heading.Children.Add(regularOpenTwo);
        regularSleep=new NeonaButton617 {
            Content="Усыпить фоновую A",Padding=new Thickness(9,6,9,6),
            Margin=new Thickness(0,5,0,0),Foreground=White,
            Background=new SolidColorBrush(Color.FromRgb(45,76,105)),
            BorderThickness=new Thickness(0)
        };
        regularSleep.Click+=async (sender,args)=>await RunUiWork(async ()=>{
            try{
                var result=await SuspendRegular("one");
                regularMessage.Text=Convert.ToBoolean(result["suspended"])?
                    "Фоновая A приостановлена без закрытия":
                    "Сон отказан — страница оставлена открытой";
            }catch(Exception ex){regularMessage.Text="Сон запрещён: "+ex.Message;}
        });
        heading.Children.Add(regularSleep);
        regularWake=new NeonaButton617 {
            Content="Пробудить A",Padding=new Thickness(9,6,9,6),
            Margin=new Thickness(0,5,0,0),Foreground=White,
            Background=new SolidColorBrush(Color.FromRgb(45,76,105)),
            BorderThickness=new Thickness(0)
        };
        regularWake.Click+=async (sender,args)=>await RunUiWork(async ()=>{
            try{await WakeRegular("one");regularMessage.Text="A пробуждена без Reload";}
            catch(Exception ex){regularMessage.Text=ex.Message;}
        });
        heading.Children.Add(regularWake);
        regularMessage=Text("Автосон отключён; только localhost.",10,Muted);
        regularMessage.Margin=new Thickness(0,5,0,0);
        heading.Children.Add(regularMessage);
        }
        else
        {

            workspaceGroupsList=new StackPanel();
            groupListScroll=new ScrollViewer{Content=workspaceGroupsList,MaxHeight=360,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            heading.Children.Add(Text("Рабочие группы",13,White,true));
            if(working&&!readonlyConnector&&!agentParallelTest&&!ownerAcceptance){SetupMessengerOnly672(heading);SetupNativePasswords677(heading);SetupOwnerVault678(heading);SetupOwnerAutofill682(heading);}else LoadMessengerOnly672();
            heading.Children.Add(groupListScroll);
            var addGroup=new NeonaButton617{Content="+ Группа",Padding=new Thickness(5,3,5,3),HorizontalAlignment=HorizontalAlignment.Left};
            System.Windows.Automation.AutomationProperties.SetAutomationId(addGroup,"NeonaGroupAdd");
            addGroup.Click+=(sender,args)=>CreateOwnerGroup();
            var actions4=new StackPanel{Orientation=Orientation.Horizontal};
            actions4.Children.Add(addGroup);
            var grab63=new NeonaButton617{Content="↓ Видео",ToolTip="Скачать целиком по ссылке ВК или ОК"};
            grab63.Click+=(o,e)=>{var t=SelectedOrdinaryTab();var c=t!=null&&t.View!=null?t.View.CoreWebView2:null;
                if(views.ContainsKey(selected)&&views[selected].IsVisible)c=views[selected].CoreWebView2;
                Download63(c==null?"":Link63(c.Source));};
            if(!readonlyConnector)actions4.Children.Add(grab63);var diagnostics4=new NeonaButton617{Content="  MCP · Диагностика  "};
            diagnostics4.Click+=(sender,args)=>Diagnostics4();actions4.Children.Add(diagnostics4);heading.Children.Add(actions4);if(working&&!readonlyConnector&&!agentParallelTest&&!ownerAcceptance)Setup64(heading);
            workspaceNameStatus=Text("",10,Muted);
            System.Windows.Automation.AutomationProperties.SetAutomationId(workspaceNameStatus,"NeonaWorkspaceNameStatus");
            heading.Children.Add(workspaceNameStatus);
            RefreshWorkspacePicker();
        }
        DockPanel.SetDock(heading,Dock.Top);
        sidebar.Children.Add(heading);
        ScrollViewer scroll=new ScrollViewer{
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled
        };
        DockPanel.SetDock(scroll,Dock.Top);
        sidebar.Children.Add(scroll);
        StackPanel items=new StackPanel {Margin=new Thickness(14,10,14,16)};
        scroll.Content=items;
        foreach(string service in Services)
        {
            Border group=new Border {
                Background=new SolidColorBrush(Color.FromRgb(35,51,72)),
                CornerRadius=new CornerRadius(8),Margin=new Thickness(0,0,0,12),
                Padding=new Thickness(11,10,11,11)
            };
            StackPanel inner=new StackPanel();
            var caption621=Text(ServiceName(service),14,White,true);
            caption621.VerticalAlignment=VerticalAlignment.Center;
            var row621=new StackPanel{Orientation=Orientation.Horizontal};
            row621.Children.Add(ServiceIcon621(service));
            row621.Children.Add(caption621);
            inner.Children.Add(row621);
            foreach(string role in Roles)
            {
                string key=service+":"+role;
                StackPanel line=new StackPanel {Margin=new Thickness(0,6,0,0)};
                Button button=new NeonaButton617{
                    Content=(role=="work"?"Рабочий":"Личный")+" · открыть",
                    Background=new SolidColorBrush(Color.FromRgb(45,69,94)),
                    Foreground=White,Padding=new Thickness(7),
                    HorizontalContentAlignment=HorizontalAlignment.Left,
                    BorderThickness=new Thickness(0)
                };
                string assigned=key;
                button.Click+=async (sender,e)=>{ if(working){if(OwnerUiAllowed())await RunUiWork(()=>OpenWorking(assigned));}else Select(assigned); };
                if(working){
                    // Two explicitly different actions: switch to an existing WebView2
                    // versus reload this specific existing communication profile.
                    var controlRow=new DockPanel{LastChildFill=true};
                    var reloadSlot=new NeonaButton617{
                        Content="⟳",Width=38,Margin=new Thickness(5,0,0,0),
                        Background=new SolidColorBrush(Color.FromRgb(51,74,98)),
                        Foreground=White,Padding=new Thickness(5),
                        BorderThickness=new Thickness(0),
                        ToolTip="Обновить именно этот аккаунт (перезагрузит страницу)"
                    };
                    System.Windows.Automation.AutomationProperties.SetAutomationId(
                        reloadSlot,"NeonaSlotReload-"+service+"-"+role);
                    reloadSlot.Click+=(sender,e)=>{
                        if(!OwnerUiAllowed())return;
                        ReloadWorkingSlot(assigned);
                    };
                    DockPanel.SetDock(reloadSlot,Dock.Right);
                    controlRow.Children.Add(reloadSlot);
                    controlRow.Children.Add(button);
                    line.Children.Add(controlRow);
                }else line.Children.Add(button);
                TextBlock indicator=Text(working?"Не открыт":"Не проверен",10,Muted);
                indicator.Margin=new Thickness(1,4,0,0);
                line.Children.Add(indicator);
                indicators[key]=indicator;if(working&&!readonlyConnector)line.Children.Add(Badge694(key));
                inner.Children.Add(line);
            }
            group.Child=inner;items.Children.Add(group);
        }

        Grid centre=new Grid{Margin=new Thickness(15)};
        centre.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        centre.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        centre.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        summary=Text("Загрузка изолированных WebView2...",13,White,true);
        summary.Margin=new Thickness(4,4,0,14);
        var top=new StackPanel();
        top.Children.Add(summary);
        if(working){
            workspaceTabStrip=new StackPanel{Orientation=Orientation.Horizontal};
            System.Windows.Automation.AutomationProperties.SetAutomationId(workspaceTabStrip,"NeonaWorkspaceTabStrip");
            workspaceTabScroll=new ScrollViewer{Content=workspaceTabStrip,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Visibility=Visibility.Collapsed,Margin=new Thickness(0,0,0,8)};
            top.Children.Add(workspaceTabScroll);
            var addressBar=new DockPanel{LastChildFill=true,Margin=new Thickness(0,0,0,5)};
            historyBack=new NeonaButton617{Content="← Назад",Padding=new Thickness(7,5,7,5),IsEnabled=false};
            historyForward=new NeonaButton617{Content="Вперёд →",Padding=new Thickness(7,5,7,5),IsEnabled=false};
            historyReload=new NeonaButton617{Content="⟳ Обновить",Padding=new Thickness(7,5,7,5),IsEnabled=false};
            System.Windows.Automation.AutomationProperties.SetAutomationId(historyBack,"NeonaHistoryBack");
            System.Windows.Automation.AutomationProperties.SetAutomationId(historyForward,"NeonaHistoryForward");
            System.Windows.Automation.AutomationProperties.SetAutomationId(historyReload,"NeonaHistoryReload");
            historyBack.Click+=(sender,args)=>NavigateHistory(false);
            historyForward.Click+=(sender,args)=>NavigateHistory(true);
            historyReload.Click+=(sender,args)=>ReloadCurrentTab();
            DockPanel.SetDock(historyBack,Dock.Left);addressBar.Children.Add(historyBack);
            DockPanel.SetDock(historyForward,Dock.Left);addressBar.Children.Add(historyForward);
            DockPanel.SetDock(historyReload,Dock.Left);addressBar.Children.Add(historyReload);
            var go=new NeonaButton617{Content="Перейти",Padding=new Thickness(8,5,8,5)};
            var newTab=new NeonaButton617{Content="+ Вкладка",Padding=new Thickness(8,5,8,5),ToolTip="Открыть новую вкладку в выбранной группе"};
            ownerAddress=new TextBox{MaxLength=16384,Padding=new Thickness(5),Margin=new Thickness(0,0,5,0)};
            System.Windows.Automation.AutomationProperties.SetAutomationId(ownerAddress,"NeonaOwnerAddress");
            System.Windows.Automation.AutomationProperties.SetAutomationId(go,"NeonaOwnerNavigate");
            System.Windows.Automation.AutomationProperties.SetAutomationId(newTab,"NeonaOwnerNewTab");
            go.Click+=async (sender,args)=>await RunUiWork(()=>OwnerAddressAction(false));
            newTab.Click+=async (sender,args)=>await RunUiWork(()=>OwnerAddressAction(true));
            ownerAddress.KeyDown+=async (sender,args)=>{if(args.Key==System.Windows.Input.Key.Enter){args.Handled=true;await RunUiWork(()=>OwnerAddressAction(false));}};
            var clear681=new NeonaButton617{Content="×",Padding=new Thickness(10,5,10,5),ToolTip="Очистить адресную строку, не меняя страницу"};
             System.Windows.Automation.AutomationProperties.SetAutomationId(clear681,"NeonaClearAddress681");
             System.Windows.Automation.AutomationProperties.SetName(clear681,"Очистить адресную строку");
             clear681.Click+=(o,e)=>{if(OwnerUiAllowed()){ownerAddress.Clear();ownerAddress.Focus();}};
             DockPanel.SetDock(newTab,Dock.Right);addressBar.Children.Add(newTab);
            DockPanel.SetDock(go,Dock.Right);addressBar.Children.Add(go);DockPanel.SetDock(clear681,Dock.Right);addressBar.Children.Add(clear681);addressBar.Children.Add(ownerAddress);
            top.Children.Add(addressBar);
            moveTabButton=new NeonaButton617{Content="Переместить в группу",IsEnabled=false,Padding=new Thickness(7,4,7,4),HorizontalAlignment=HorizontalAlignment.Left};
            System.Windows.Automation.AutomationProperties.SetAutomationId(moveTabButton,"NeonaMoveTab");
            moveTabButton.Click+=(sender,args)=>ShowMoveTargets();
            var moveBar=new WrapPanel{Orientation=Orientation.Horizontal};
            moveBar.Children.Add(moveTabButton);
            copyTabButton=new NeonaButton617{Content="Открыть копию в другой группе",Padding=new Thickness(7,4,7,4),Margin=new Thickness(8,0,0,0),IsEnabled=false};
            System.Windows.Automation.AutomationProperties.SetAutomationId(copyTabButton,"NeonaCopyTab");
            copyTabButton.Click+=(o,e)=>ShowCopyTargets();
            moveBar.Children.Add(copyTabButton);
            var access58=new NeonaButton617{Content="Разрешения",Padding=new Thickness(6,4,6,4)};
            var menu58=new ContextMenu();
            foreach(var perm58 in new[]{CoreWebView2PermissionKind.Camera,CoreWebView2PermissionKind.Notifications,CoreWebView2PermissionKind.ClipboardRead}){
                var item58=new MenuItem{Header=Permission58(perm58)};
                item58.Click+=(a,b)=>ManageMic56(access58,perm58);menu58.Items.Add(item58);
            }
            access58.Click+=(a,b)=>{menu58.PlacementTarget=access58;menu58.IsOpen=true;};
            moveBar.Children.Add(access58);
            var mic56=new NeonaButton617{Content="Микрофон",ToolTip="Доступ к микрофону для этого сайта",Padding=new Thickness(7,4,7,4),Margin=new Thickness(8,0,8,0)};
            System.Windows.Automation.AutomationProperties.SetAutomationId(mic56,"NeonaMicrophone");
            mic56.Click+=(o,e)=>ManageMic56(mic56);
            moveBar.Children.Add(mic56);
            var stop57=new NeonaButton617{Content="Пауза MCP",Padding=new Thickness(6,4,6,4),ToolTip="Блокирует новые команды до возобновления или перезапуска"};
            stop57.Click+=(o,e)=>{paused57=!paused57;stop57.Content=paused57?"Возобновить MCP":"Пауза MCP";};
            moveBar.Children.Add(stop57);
            var files57=new NeonaButton617{Content="Загрузки",Padding=new Thickness(6,4,6,4)};
            files57.Click+=(o,e)=>{
                var panel57=new StackPanel{Margin=new Thickness(10)};
                var win57=new Window{Owner=window,Title="Загрузки за сеанс",Width=720,Height=440,Content=new ScrollViewer{Content=panel57}};
                var refresh57=new NeonaButton617{Content="Обновить список"};
                refresh57.Click+=(a,b)=>{
                    panel57.Children.Clear();panel57.Children.Add(refresh57);
                    foreach(var j in jobs5.AsEnumerable().Reverse().Take(100)){
                        var path57=j.path;
                        var item57=new NeonaButton617{Content=new TextBlock{Text=j.state+" · "+j.bytes+" Б · "+j.name+" "+j.error+"\n"+path57,TextWrapping=TextWrapping.Wrap},HorizontalContentAlignment=HorizontalAlignment.Left,Padding=new Thickness(6),IsEnabled=j.state=="completed"&&File.Exists(path57)};
                        item57.Click+=(x,y)=>{try{System.Diagnostics.Process.Start("explorer.exe","/select,\""+path57+"\"");}catch{}};
                        panel57.Children.Add(item57);
                    }
                };
                refresh57.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win57.Show();
            };
            moveBar.Children.Add(files57);
            var emoji20261223=new NeonaButton617{Content=EmojiLabelV4(),Padding=new Thickness(6,4,6,4),ToolTip="ChatGPT: Noto 3D → Noto 2D → Windows. Если 3D недоступен, используется 2D."};
            System.Windows.Automation.AutomationProperties.SetAutomationId(emoji20261223,"NeonaEmojiStyle");
            emoji20261223.Click+=async (a,b)=>{if(OwnerUiAllowed())await RunUiWork(()=>ToggleEmoji20261223(emoji20261223));};
            moveBar.Children.Add(emoji20261223);
            var find58=new NeonaButton617{Content="Вкладки · поиск",Padding=new Thickness(6,4,6,4)};
            find58.Click+=(a,b)=>Tabs58();moveBar.Children.Add(find58);
            var agent59=new TextBlock{Foreground=Brushes.LightSkyBlue,Margin=new Thickness(7,4,0,0)};
            moveBar.Children.Add(agent59);
            var timer59=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
            timer59.Tick+=(x,y)=>{
                try{
                    var f=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeonaBrowserControl",activeWorkspace+".last");
                    agent59.Text=File.Exists(f)&&(DateTime.UtcNow-File.GetLastWriteTimeUtc(f)).TotalSeconds<15?"MCP · "+File.ReadAllText(f):"";
                }catch{agent59.Text="";}
            };
            timer59.Start();window.Closed+=(x,y)=>timer59.Stop();
            returnMoveButton=new NeonaButton617{Visibility=Visibility.Collapsed,Padding=new Thickness(7,4,7,4),Margin=new Thickness(8,0,0,0)};
            System.Windows.Automation.AutomationProperties.SetAutomationId(returnMoveButton,"NeonaReturnTab");
            returnMoveButton.Click+=(o,e)=>ReturnMovedTab();
            moveBar.Children.Add(returnMoveButton);moveBar.Children.Add(Text("Ctrl + \u043f\u0435\u0440\u0435\u0442\u0430\u0441\u043a\u0438\u0432\u0430\u043d\u0438\u0435 \u2014 \u043a\u043e\u043f\u0438\u044f",11,Muted));top.Children.Add(moveBar);
            moveConfirmation=Text("",12,White);
            moveConfirmation.TextWrapping=TextWrapping.Wrap;
            System.Windows.Automation.AutomationProperties.SetAutomationId(moveConfirmation,"NeonaMoveConfirmation");
            top.Children.Add(moveConfirmation);
            moveTargets=new StackPanel{Visibility=Visibility.Collapsed,Margin=new Thickness(0,3,0,4)};
            System.Windows.Automation.AutomationProperties.SetAutomationId(moveTargets,"NeonaMoveTargets");
            moveTargetScroll=new ScrollViewer{Content=moveTargets,MaxHeight=145,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Visibility=Visibility.Collapsed};
            top.Children.Add(moveTargetScroll);
            var handoff=new DockPanel{LastChildFill=true,Margin=new Thickness(0,0,0,4)};
            ownerHandoffTarget=new ComboBox{DisplayMemberPath="Value",SelectedValuePath="Key",Padding=new Thickness(4)};
            System.Windows.Automation.AutomationProperties.SetAutomationId(ownerHandoffTarget,"NeonaOwnerHandoffTarget");
            var give=new NeonaButton617{Content="Передать чтение",Padding=new Thickness(8,5,8,5)};
            var revoke=new NeonaButton617{Content="Отозвать",Padding=new Thickness(8,5,8,5)};
            var close=new NeonaButton617{Content="Закрыть ручную вкладку",Padding=new Thickness(8,5,8,5)};
            System.Windows.Automation.AutomationProperties.SetAutomationId(give,"NeonaOwnerGrantRead");
            System.Windows.Automation.AutomationProperties.SetAutomationId(revoke,"NeonaOwnerRevokeRead");
            System.Windows.Automation.AutomationProperties.SetAutomationId(close,"NeonaOwnerCloseTab");
            give.Click+=async (sender,args)=>await RunUiWork(OwnerGrantRead);
            revoke.Click+=(sender,args)=>{if(!OwnerUiAllowed())return;var t=SelectedManualTab();if(t!=null){RevokeManual(t);ownerAddressStatus.Text="Доступ отозван.";}};
            close.Click+=(sender,args)=>CloseManualTab();
            DockPanel.SetDock(close,Dock.Right);handoff.Children.Add(close);
            DockPanel.SetDock(revoke,Dock.Right);handoff.Children.Add(revoke);
            DockPanel.SetDock(give,Dock.Right);handoff.Children.Add(give);handoff.Children.Add(ownerHandoffTarget);
            top.Children.Add(handoff);
            ownerAddressStatus=Text("Личный постоянный профиль недоступен агентам.",10,Muted);
            System.Windows.Automation.AutomationProperties.SetAutomationId(ownerAddressStatus,"NeonaOwnerAddressStatus");
            top.Children.Add(ownerAddressStatus);
        }
        Grid.SetRow(top,0);centre.Children.Add(top);

        display=new Grid{Background=Brushes.White};
        Grid.SetRow(display,1);centre.Children.Add(display);

        if(!working){
            TextBlock note=Text(
                "Только локальные нейтральные страницы. Реальные аккаунты и внешние маршруты отключены.",10,Muted);
        note.Margin=new Thickness(3,10,0,0);
        Grid.SetRow(note,2);centre.Children.Add(note);
        }
        Grid.SetColumn(centre,2);main.Children.Add(centre);

        // Native WPF panel lives INSIDE THE SAME window. It contains NO
        // cloned ChatPins catalogue or its own database.
        if(!working){BuildNativePins(main);BuildNativePlanner(main);}

        foreach(string service in Services)
        foreach(string role in Roles)
        {
            string key=service+":"+role;
            WebView2 v=new WebView2();
            Border frame=new Border{Child=v,Visibility=Visibility.Collapsed};
            views[key]=v;frames[key]=frame;
            display.Children.Add(frame);
            string assigned=key;
            v.NavigationStarting+=(sender,args)=>{
                if(!AllowedUrl(assigned,args.Uri))
                    args.Cancel=true;
                else
                    navCounts[assigned]++;
            };
            v.CoreWebView2InitializationCompleted+=(sender,args)=>{
                if(args.IsSuccess && v.CoreWebView2!=null)
                {
                    if(working){ConfigureWorkingView(v,assigned);return;}
                    v.CoreWebView2.NewWindowRequested+=(a,b)=>{b.Handled=true;};
                    v.CoreWebView2.PermissionRequested+=(a,b)=>{
                        b.State=CoreWebView2PermissionState.Deny;
                    };
                }
            };
        }
        if(!working)
        {
        chatFrame=new Border{Child=chatMock,Visibility=Visibility.Collapsed};
        display.Children.Add(chatFrame);
        chatMock.NavigationStarting+=(sender,args)=>{
            if(!AllowedChatMockUrl(args.Uri))
                args.Cancel=true;
            else
                chatNavigationCount++;
        };
        chatMock.CoreWebView2InitializationCompleted+=(sender,args)=>{
            if(args.IsSuccess && chatMock.CoreWebView2!=null)
            {
                chatMock.CoreWebView2.NewWindowRequested+=(a,b)=>{b.Handled=true;};
                chatMock.CoreWebView2.PermissionRequested+=(a,b)=>{
                    b.State=CoreWebView2PermissionState.Deny;
                };
                chatMock.CoreWebView2.WebMessageReceived+=(a,b)=>OnMockChatMessage(b);
            }
        };
        }
        if(readonlyConnector){sidebar.IsEnabled=false;top.IsEnabled=false;}
        window.PreviewMouseMove+=OwnerDragMove;
        window.PreviewMouseLeftButtonUp+=OwnerDragRelease;
        window.LostMouseCapture+=(o,e)=>{if(!releasingDrag&&ReferenceEquals(e.OriginalSource,window)&&draggedTab!=null)CancelOwnerDrag("drag_capture_lost");};
        window.PreviewKeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape&&draggedTab!=null){e.Handled=true;CancelOwnerDrag("drag_cancelled");}};
        window.Deactivated+=(o,e)=>{if(draggedTab!=null||armedDragTab!=null)CancelOwnerDrag("drag_foreground_lost");};
        window.Content=main;
        window.Loaded+=async (sender,args)=>{TracePhase("window_loaded");await RunUiWork(working? (Func<Task>)InitializeWorking : Initialize);};
        window.Closing+=DisposeBeforeClose;
        Select("telegram:work");
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern ulong GetTickCount64();
    private void TracePhase(string phase)
    {
        if(!backgroundUiTest)return;
        var own=window==null?IntPtr.Zero:new System.Windows.Interop.WindowInteropHelper(window).Handle;
        var foreground=GetForegroundWindow();
        Emit(new Dictionary<string,object>{{"event","focus_phase"},{"phase",phase},{"tick_ms",GetTickCount64()},{"own_foreground",own!=IntPtr.Zero&&foreground==own}});
    }
    private bool OwnerUiAllowed()
    {
        return !readonlyConnector&&!agentParallelTest&&OwnerForeground();
    }
    private async Task RunUiWork(Func<Task> action)
    {
        window.Dispatcher.VerifyAccess();
        if(stopping)return;
        activeUiWork++;
        try { await action(); }
        finally
        {
            activeUiWork--;
            QueueCloseWhenDrained();
        }
    }

    private void QueueCloseWhenDrained()
    {
        if(!stopping || activeUiWork!=0 || closeQueued || shutdownDisposalStarted)return;
        closeQueued=true;
        window.Dispatcher.BeginInvoke(new Action(()=>{
            closeQueued=false;
            if(!shutdownDisposalStarted && activeUiWork==0)window.Close();
        }));
    }

    private void RequestStop()
    {
        window.Dispatcher.VerifyAccess();
        if(stopping)return;
        TracePhase("close_requested");stopping=true;StopAgentBridge();StopLocalVerification();
        if(markerTimer!=null)markerTimer.Stop();

        window.IsEnabled=false;
        // Shutdown must not rely on any later RPC to release a synthetic race gate.
        foreach(var tab in regularTabs.Values.ToArray())
        {
            var gate=tab.TestPreflightGate;
            if(gate!=null)gate.TrySetCanceled();
        }
        QueueCloseWhenDrained();
    }

    private void DisposeBeforeClose(object sender,System.ComponentModel.CancelEventArgs args)
    {
        window.Dispatcher.VerifyAccess();
        RequestStop();
        if(activeUiWork!=0)
        {
            args.Cancel=true;
            return;
        }
        if(shutdownDisposalStarted)return;
        if(workspaceTabsReady&&!agentParallelTest&&publicAgentTabs.Values.Any(t=>t.OwnerPersistent&&!t.PopupPending&&Stored694(t).StartsWith("https://chatgpt.com/c/",StringComparison.Ordinal)))try{SaveWorkspaceTabs();}catch{OwnerDiagnostic("chat_shutdown_save_failed");}
        shutdownDisposalStarted=true;if(timer64!=null)timer64.Stop();Stop64();if(mira64!=null)mira64.Dispose();
        TracePhase("dispose_begin");
        var controls=new List<KeyValuePair<string,WebView2>>(views);
        controls.Add(new KeyValuePair<string,WebView2>("chat-mock",chatMock));
        foreach(var tab in publicAgentTabs.Values)controls.Add(new KeyValuePair<string,WebView2>(tab.Key,tab.View));
        foreach(var tab in regularTabs.Values)
            controls.Add(new KeyValuePair<string,WebView2>("regular:"+tab.Key,tab.View));

        var seen=new HashSet<WebView2>();
        var errors=new List<Dictionary<string,object>>();
        int disposed=0;
        foreach(var pair in controls)
        {
            if(pair.Value==null || !seen.Add(pair.Value))continue;
            try { pair.Value.Dispose(); disposed++; }
            catch(Exception ex)
            {
                errors.Add(new Dictionary<string,object>{
                    {"view",pair.Key},{"type",ex.GetType().FullName},{"hresult",ex.HResult}
                });
            }
        }
        shutdownDisposeFailures=errors.Count;
        shutdownDisposalCompleted=true;
        TracePhase("dispose_end");
        // Keep stdout JSON-RPC stable; the harness can inspect stderr for
        // proof of disposal, including failures that still return nonzero.
        Console.Error.WriteLine(json.Serialize(new Dictionary<string,object>{
            {"event","shutdown-disposal"},{"dispatcher_access",window.Dispatcher.CheckAccess()},
            {"active_ui_work",activeUiWork},{"attempted",seen.Count},{"disposed",disposed},
            {"failures",errors}
        }));
    }

    // Dot. Изолированный WebView2 не регистрируется ни в группах, ни в MCP.
    // Пользователь указывает адрес своего Dot локально.
      static string dotConfig36="ready";
      static readonly string miraUrl64=ReadDotUrl();
      static string ReadDotUrl(){
          try{
              string s=File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"dot-url.txt")).Trim();
              Uri u;
              if(Uri.TryCreate(s,UriKind.Absolute,out u)&&u.Scheme=="https"&&u.Host=="chatgpt.com"&&u.IsDefaultPort&&u.UserInfo==""&&System.Text.RegularExpressions.Regex.IsMatch(u.AbsolutePath,@"^/dots/[a-zA-Z0-9_~-]+/?$"))return u.GetLeftPart(UriPartial.Path);
          dotConfig36="dot_url_invalid";
            }catch(FileNotFoundException){dotConfig36="dot_url_missing";}catch{dotConfig36="dot_url_unreadable";}
            return "https://chatgpt.com/";
      }
    static readonly string miraBase64=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Voice");
    // Имя берём только с привязанной страницы Dot. Команды голоса независимы.
    Button dotOpen620;
    string dotName620="";
    string DotTitle620 { get {return dotName620.Length==0?"Dot":dotName620+" · Dot";} }
    bool checking620;
    DateTime next620;
    async Task Name620(){
        if(checking620||stopping||mira64==null||mira64.CoreWebView2==null)return;
        var core=mira64.CoreWebView2;
        if(!DotMatch36(core.Source))return;
        checking620=true;
        try{
            var raw=await core.ExecuteScriptAsync(@"(()=>{
             const names=[...document.querySelectorAll('button[aria-label], [role=button][aria-label]')].filter(e=>e.getClientRects().length&&!e.closest('aside,nav,article,[data-message-author-role]')).map(e=>{
              const a=e.getAttribute('aria-label').trim();
              const m=a.match(/^Открыть профиль\s+(.+)$/i)||a.match(/^Open\s+(.+?)(?:'s)?\s+profile$/i);
              return m?m[1].trim():'';
             }).filter(Boolean);
             const unique=[...new Set(names)];
             return unique.length===1?unique[0]:'';
            })()");
            string n=json.Deserialize<string>(raw);
            if(!DotMatch36(core.Source)||String.IsNullOrWhiteSpace(n)||n.Length>64||n.Any(Char.IsControl)||n==dotName620)return;
            dotName620=n;dotOpen620.Content=DotTitle620;
            if(miraFrame64.Visibility==Visibility.Visible)summary.Text=DotTitle620;
        }catch{}finally{checking620=false;}
    }
    WebView2 mira64;
    Border miraFrame64;
    TextBlock miraLabel64;
    Button miraSwitch64;
    string finish67="стоп",phrase64="Ассистент слушай",phase64="off";
    bool enabled64,opening64,ticking64;
    int epoch64;
    DateTime since64=DateTime.UtcNow;
    System.Diagnostics.Process listener64;
    System.Windows.Threading.DispatcherTimer timer64;
    string Config64(){return Path.Combine(miraBase64,"settings.json");}
    void Note64(string t){if(miraLabel64!=null)miraLabel64.Text=t;}
    void Setup64(StackPanel heading){
        var bar=new WrapPanel{Margin=new Thickness(0,5,0,2)};
        var open=dotOpen620=new NeonaButton617{Content=DotTitle620,MaxWidth=105,Padding=new Thickness(6,3,6,3)};
        var opt=new NeonaButton617{Content="⚙ Фразы",Padding=new Thickness(5,3,5,3)};
        miraSwitch64=new NeonaButton617{Padding=new Thickness(6,3,6,3)};
        miraLabel64=Text("",10,Muted);miraLabel64.TextWrapping=TextWrapping.Wrap;
        var monitor685=new NeonaButton617{Content="◉ MCP · Активность",Padding=new Thickness(7,3,7,3),ToolTip="Реальные вызовы MCP в реальном времени",Background=new SolidColorBrush(Color.FromRgb(32,98,118)),Foreground=White};
        System.Windows.Automation.AutomationProperties.SetAutomationId(monitor685,"NeonaMcpMonitor685");
        monitor685.Click+=async(o,e)=>{if(OwnerUiAllowed())await RunUiWork(ShowMonitor685);};
        bar.Children.Add(open);bar.Children.Add(monitor685);bar.Children.Add(miraSwitch64);bar.Children.Add(opt);heading.Children.Insert(1,bar);heading.Children.Insert(2,miraLabel64);Attach694(heading,monitor685);
        try{var cfg=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Config64()));var p=AgentString(cfg,"phrase");if(Valid64(p)){phrase64=p;var f=AgentString(cfg,"finish");if(Valid64(f)&&f!=p)finish67=f;enabled64=Convert.ToBoolean(cfg["enabled"]);}}catch{}
        Switch64();
        open.Click+=async(o,e)=>{await Init64(true);};
        miraSwitch64.Click+=async(o,e)=>{
            if(enabled64){await Cancel64();Enable64(false);return;}
            if(MessageBox.Show(window,"Пока Neona открыта и Dot авторизован, локальный распознаватель будет слушать микрофон, в том числе в фоне. «"+phrase64+"» включает диктовку Dot. Отдельное «"+finish67+"» отправляет запись Dot. Команды может произнести любой рядом. Включать и при следующих запусках?","Голос Dot",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            Enable64(true);await Init64(true);
        };
        opt.Click+=(o,e)=>{
            var panel=new StackPanel{Margin=new Thickness(12)};
            var txt=new TextBox{Text=phrase64,Padding=new Thickness(6),MaxLength=60};
            var end67=new TextBox{Text=finish67,Padding=new Thickness(6),MaxLength=60};
            var save=new NeonaButton617{Content="Сохранить фразы",IsDefault=true,Margin=new Thickness(0,10,0,0)};
            var win=new Window{Title="Dot · голосовые команды",Owner=window,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=435,SizeToContent=SizeToContent.Height,Content=panel};
            panel.Children.Add(new TextBlock{Text="Активация · русские слова. Говорите отдельно от сообщения.",TextWrapping=TextWrapping.Wrap});panel.Children.Add(txt);
            panel.Children.Add(new TextBlock{Text="Фраза отправки · произнесите отдельно после паузы. Запись до 5 минут.",TextWrapping=TextWrapping.Wrap});panel.Children.Add(end67);panel.Children.Add(save);
            save.Click+=async(a,b)=>{var p=System.Text.RegularExpressions.Regex.Replace(txt.Text.Trim().ToLowerInvariant().Replace('ё','е'),@"[\s,!.?—-]+"," ").Trim();
                var f=System.Text.RegularExpressions.Regex.Replace(end67.Text.Trim().ToLowerInvariant().Replace('ё','е'),@"[\s,!.?—-]+"," ").Trim();
                if(!Valid64(p)||!Valid64(f)||p==f){MessageBox.Show(win,"Укажите две разные фразы по 1–8 русских слов.");return;}
                await Cancel64();Stop64();phrase64=p;finish67=f;Enable64(enabled64);win.Close();};
            win.ShowDialog();
        };
    }
    // Owner-only local monitor; independent, non-modal and never an agent workspace.
    const string MonitorUrl685="http://127.0.0.1:18788/activity";
    Window monitorWindow685;
    string monitorAuxGroup694=null,monitorAuxId694=null;
    void AdoptMonitor694(){monitorAuxGroup694=null;monitorAuxId694=null;}
    async Task<Dictionary<string,object>> ActivityAux694(string id,Dictionary<string,object> cmd)
    {
        if(cmd.Count!=5||cmd.Keys.Any(k=>!new[]{"id","op","action","group","view"}.Contains(k)))return BridgeError(id,"invalid_fields");
        string a=AgentString(cmd,"action"),g=AgentString(cmd,"group"),v=AgentString(cmd,"view");
        if(!ValidAgentId(g)||!ValidAgentId(v)||!new[]{"open","status","close"}.Contains(a))return BridgeError(id,"invalid_fields");
        if(readonlyConnector||agentParallelTest||stopping||!agentWorkspaces.ContainsKey(g)||agentWorkspaces[g].Closed)return BridgeError(id,"activity_scope");
        if(a=="open"){
            if(monitorWindow685!=null)return BridgeError(id,monitorAuxId694==null?"activity_owned_by_user":"activity_busy");
            await ShowMonitor685Core(g,v);
            if(monitorWindow685==null||monitorAuxGroup694!=g||monitorAuxId694!=v)return BridgeError(id,"activity_unavailable");
            return new Dictionary<string,object>{{"id",id},{"ok",true},{"state","open"},{"view",v}};
        }
        if(monitorWindow685==null)return BridgeError(id,"activity_not_owned");
        if(monitorAuxId694==null)return BridgeError(id,"activity_owned_by_user");
        if(monitorAuxGroup694!=g||monitorAuxId694!=v)return BridgeError(id,"activity_not_owned");
        if(a=="status")return new Dictionary<string,object>{{"id",id},{"ok",true},{"state","open"},{"view",v}};
        var box=monitorWindow685;
        var hwnd=new System.Windows.Interop.WindowInteropHelper(box).Handle;var fg=GetForegroundWindow();
        if(box.IsActive||fg==hwnd||GetAncestor(fg,2)==hwnd){AdoptMonitor694();return BridgeError(id,"activity_owned_by_user");}
        box.Close();
        return monitorWindow685==null?new Dictionary<string,object>{{"id",id},{"ok",true},{"state","closed"},{"verified",true}}:BridgeError(id,"activity_unavailable");
    }

    Window helpWindow694;
    bool OwnerDialogUiAllowed694(Window surface)
    {
        if(readonlyConnector||agentParallelTest||stopping||surface==null||!surface.IsActive||!surface.IsVisible||!surface.IsEnabled)return false;
        if(!(surface==monitorWindow685||surface==helpWindow694))return false;
        var hwnd=new System.Windows.Interop.WindowInteropHelper(surface).Handle;
        var foreground=GetForegroundWindow();
        return hwnd!=IntPtr.Zero&&foreground!=IntPtr.Zero&&(foreground==hwnd||GetAncestor(foreground,2)==hwnd);
    }

    static bool MonitorUrl685Allowed(string url){return String.Equals(url,MonitorUrl685,StringComparison.Ordinal);}
    async Task ShowMonitor685(){await ShowMonitor685Core(null,null);}
    async Task ShowMonitor685Core(string agentGroup,string viewId){
        bool agentView=agentGroup!=null;
        if(stopping||sharedEnvironment==null||(agentView?(readonlyConnector||agentParallelTest):!OwnerUiAllowed()))return;
        if(monitorWindow685!=null){if(agentView)return;AdoptMonitor694();if(monitorWindow685.WindowState==WindowState.Minimized)monitorWindow685.WindowState=WindowState.Normal;monitorWindow685.Activate();return;}
        if(!TunnelPanel.Local(18788)){if(agentView)return;MessageBox.Show(window,"Локальная панель не запущена. Проверьте подключение и доступность порта 18788.");return;}
        var web=new WebView2();
        var box=new Window{Owner=window,Title="Neona · Активность MCP",Width=1080,Height=690,MinWidth=650,MinHeight=420,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,ShowActivated=!agentView};
        var layout693=new System.Windows.Controls.DockPanel();
        var actions693=new System.Windows.Controls.WrapPanel();
        System.Windows.Controls.DockPanel.SetDock(actions693,System.Windows.Controls.Dock.Top);
        layout693.Children.Add(actions693);layout693.Children.Add(web);box.Content=layout693;
        foreach(string mode693 in new[]{"help","export","connect","jobs"}){
            var button693=new NeonaButton617{Content=mode693=="help"?"Помощь":mode693=="export"?"Скачать технический журнал · все до 300":mode693=="connect"?"MCP-подключение":"Сценарии",Margin=new Thickness(4),Padding=new Thickness(8,5,8,5)};
            button693.Click+=(s693,e693)=>{
                if(!OwnerDialogUiAllowed694(box))return;
                AdoptMonitor694();
                if(mode693=="help"){Help694(box);return;}
                if(mode693=="export"){RunOwner694("export","",box);return;}
                RunOwner694(mode693,"",box);
            };
            actions693.Children.Add(button693);
        }
        monitorWindow685=box;monitor694=web;lastRoutes694="";monitorAuxGroup694=agentGroup;monitorAuxId694=viewId;
        bool shown694=false;box.Activated+=(o,e)=>{if(shown694&&agentView&&ReferenceEquals(monitorWindow685,box))AdoptMonitor694();};
        bool closed=false;
        box.Closed+=(o,e)=>{closed=true;monitor694=null;if(ReferenceEquals(monitorWindow685,box)){monitorWindow685=null;AdoptMonitor694();}try{web.Dispose();}catch{}};
        try{
            box.Show();shown694=true;
            var options=sharedEnvironment.CreateCoreWebView2ControllerOptions();options.ProfileName="neona-public-monitor";options.IsInPrivateModeEnabled=true;
            await web.EnsureCoreWebView2Async(sharedEnvironment,options);
            if(closed||stopping)return;
            var c=web.CoreWebView2;
            if(c.Profile.ProfileName!=options.ProfileName||!c.Profile.IsInPrivateModeEnabled)throw new IOException("monitor isolation failed");
            c.Settings.AreHostObjectsAllowed=false;c.Settings.IsWebMessageEnabled=false;c.Settings.IsPasswordAutosaveEnabled=false;c.Settings.AreDevToolsEnabled=false;
            c.PermissionRequested+=(o,e)=>{e.State=CoreWebView2PermissionState.Deny;};
            c.NewWindowRequested+=(o,e)=>{e.Handled=true;};
            c.NavigationStarting+=(o,e)=>{if(!MonitorUrl685Allowed(e.Uri))e.Cancel=true;};
            c.NavigationCompleted+=(o,e)=>{lastRoutes694="";if(!closed&&!e.IsSuccess)box.Title="Neona · MCP — сервер недоступен";};
            c.Navigate(MonitorUrl685);
        }catch{if(!closed){box.Content=new TextBlock{Text="Не удалось открыть локальный монитор. Проверьте запуск MCP-сервера и откройте снова.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(20)};}}
    }
    bool Valid64(string p){return p!=null&&p.Length<=60&&System.Text.RegularExpressions.Regex.IsMatch(p,@"^[а-яА-ЯёЁ]+( [а-яА-ЯёЁ]+){0,7}\z");}
    void Switch64(){miraSwitch64.Content=enabled64?"Выключить голос":"Включить голос";Note64(enabled64?"Проверяю вкладку Dot…":"Голос выключен · «"+phrase64+"»");}
    void Enable64(bool value){
        enabled64=value;if(!value)Stop64();Switch64();
        try{File.WriteAllText(Config64(),json.Serialize(new{phrase=phrase64,finish=finish67,enabled=enabled64}));}catch{Note64("Не удалось сохранить настройки.");}
    }
    bool routing623;
    static string Route623(Uri u, out string url){
        url=u.AbsoluteUri;
        string h=u.IdnHost.ToLowerInvariant(), path=u.AbsolutePath.Trim('/');
        if(ServiceDomain(h,"instagram.com"))return "instagram";
        if(ServiceDomain(h,"vk.com")||ServiceDomain(h,"vk.ru"))return "vk";
        if(h=="web.telegram.org"||h=="t.me"||h=="telegram.me"){
            if(h=="web.telegram.org")url="https://web.telegram.org/k/"+u.Fragment;
            else{
                if(path.StartsWith("s/"))path=path.Substring(2);
                string[] parts=path.Split('/');
                if(parts[0]=="c"&&parts.Length>=3)url="https://web.telegram.org/k/#-100"+parts[1]+"_"+parts[2];
                else if(System.Text.RegularExpressions.Regex.IsMatch(path,@"^[a-zA-Z0-9_]+(/[0-9]+)?$")&&u.Query=="")
                    url="https://web.telegram.org/k/#@"+path.Replace('/','_');
                else url="https://web.telegram.org/k/#?tgaddr="+Uri.EscapeDataString(u.AbsoluteUri);
            }
            return "telegram";
        }
        if(h=="wa.me"||h=="api.whatsapp.com"||h=="web.whatsapp.com"){
            if(h=="wa.me"&&System.Text.RegularExpressions.Regex.IsMatch(path,@"^\+?[0-9]+$"))
                url="https://web.whatsapp.com/send?phone="+path.TrimStart('+')+(u.Query.Length>0?"&"+u.Query.Substring(1):"");
            else url="https://web.whatsapp.com"+u.PathAndQuery+u.Fragment;
            return "whatsapp";
        }
        if(h=="max.ru"||h=="web.max.ru"){url="https://web.max.ru"+u.PathAndQuery+u.Fragment;return "max";}
        return "";
    }
    
private static bool IgLink629(string from,string target){
 Uri u,v;
 return Uri.TryCreate(from,UriKind.Absolute,out u)&&u.Scheme=="https"&&ServiceDomain(u.IdnHost,"chatgpt.com")&&Uri.TryCreate(target,UriKind.Absolute,out v)&&v.IsDefaultPort&&v.Scheme=="https"&&v.UserInfo==""&&ServiceDomain(v.IdnHost,"instagram.com");
}
void Link623(string raw,bool ordinary=false){
        Uri u;
        if(routing623||!OwnerUiAllowed()||(!ordinary&&miraFrame64.Visibility!=Visibility.Visible)||!OwnerUrl(raw,out u)||!u.IsDefaultPort||u.Host=="chatgpt.com")return;
        routing623=true;
        window.Dispatcher.BeginInvoke(new Action(async ()=>{
            try{
                if(stopping||!OwnerUiAllowed()||(!ordinary&&miraFrame64.Visibility!=Visibility.Visible))return;
                string url,service=Route623(u,out url);
                if(service==""){ownerAddress.Text=u.AbsoluteUri;await RunUiWork(()=>OwnerAddressAction(true));return;}
                if(u.Scheme!="https")url="https"+url.Substring(4);
                string role=null;
                var box=new Window{Owner=window,Title="Открыть ссылку · "+service,SizeToContent=SizeToContent.WidthAndHeight,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};
                var panel=new StackPanel{Margin=new Thickness(18)};
                panel.Children.Add(new TextBlock{Text="В каком профиле открыть "+u.IdnHost+"?",Margin=new Thickness(4,0,4,12)});
                foreach(string r in Roles){
                    string value=r;
                    var btn=new Button{Content=r=="work"?"Рабочий":"Личный",Padding=new Thickness(18,8,18,8),Margin=new Thickness(3)};
                    btn.Click+=(a,b)=>{role=value;box.DialogResult=true;};panel.Children.Add(btn);
                }
                panel.Children.Add(new Button{Content="Отмена",IsCancel=true,Margin=new Thickness(3),Padding=new Thickness(6)});
                box.Content=panel;
                if(box.ShowDialog()!=true||role==null||stopping)return;
                string key=service+":"+role;
                if(!WorkingUrlAllowed(key,url)){Note64("Адрес недоступен для этого профиля");return;}
                await RunUiWork(async ()=>{
                    await OpenWorking(key);
                    var core=views[key].CoreWebView2;
                    if(!stopping&&selected==key&&core!=null&&core.Profile.ProfileName==key.Replace(':','-'))core.Navigate(url);
                });
            }catch{summary.Text="Не удалось открыть ссылку из Dot.";}
            finally{routing623=false;}
        }));
    }
    // Один Dot на профиль. Не выдаём URL из авторизации и не разрешаем соседние чаты.
      static bool DotMatch36(string value){
          Uri u;
          return dotConfig36=="ready" && Uri.TryCreate(value,UriKind.Absolute,out u) &&
            u.Scheme=="https" && u.IsDefaultPort && u.UserInfo=="" && u.Host=="chatgpt.com" &&
            u.AbsolutePath.TrimEnd('/')==new Uri(miraUrl64).AbsolutePath.TrimEnd('/');
      }
      string DotState36(){
          if(dotConfig36!="ready")return dotConfig36;
          if(mira64==null)return "dot_tab_missing";
          if(mira64.CoreWebView2==null)return "dot_webview_pending";
          if(opening64||mira64.CoreWebView2.Source=="about:blank")return "dot_loading";
          return DotMatch36(mira64.CoreWebView2.Source)?"opened":"dot_url_mismatch";
      }
      void Hide64(){if(miraFrame64!=null)miraFrame64.Visibility=Visibility.Collapsed;}
    void Show64(){
        foreach(var f in frames.Values)f.Visibility=Visibility.Collapsed;
        foreach(var t in publicAgentTabs.Values)AgentTabVisibility(t,false);
        foreach(var t in regularTabs.Values)t.Frame.Visibility=Visibility.Collapsed;
        if(chatFrame!=null)chatFrame.Visibility=Visibility.Collapsed;
        selected="";activeWorkspace="";currentRegular="";
        RenderWorkspaceGroups();RenderWorkspaceTabs();HideMoveTargets();
        if(ownerAddress!=null)ownerAddress.Text="";
        miraFrame64.Visibility=Visibility.Visible;summary.Text=DotTitle620;
    }
    async Task Init64(bool show){
        if(sharedEnvironment==null||stopping)return;
        if(mira64!=null){
            if(show){try{Show64();}catch{Note64("Не удалось переключиться на Dot.");return;}if(!opening64&&mira64.CoreWebView2!=null&&!DotMatch36(mira64.CoreWebView2.Source))mira64.CoreWebView2.Navigate(miraUrl64);}
            return;
        }
        opening64=true;
        try{
            mira64=new WebView2();miraFrame64=new Border{Child=mira64,Visibility=Visibility.Visible};
            display.Children.Insert(0,miraFrame64);
            if(show)Show64();
            var options=sharedEnvironment.CreateCoreWebView2ControllerOptions();options.ProfileName="neona-mira-dot";options.IsInPrivateModeEnabled=false;
            await mira64.EnsureCoreWebView2Async(sharedEnvironment,options);
            if(stopping)return;
            var c=mira64.CoreWebView2;if(c.Profile.ProfileName!=options.ProfileName)throw new IOException();
            c.Settings.AreHostObjectsAllowed=false;c.Settings.IsWebMessageEnabled=false;
            c.Settings.IsPasswordAutosaveEnabled=false;
            c.NewWindowRequested+=(o,e)=>{e.Handled=true;if(e.IsUserInitiated&&DotMatch36(c.Source))Link623(e.Uri);};
            c.PermissionRequested+=(o,e)=>{
                Uri u;bool allow=e.PermissionKind==CoreWebView2PermissionKind.Microphone&&DotMatch36(c.Source)&&Uri.TryCreate(e.Uri,UriKind.Absolute,out u)&&u.GetLeftPart(UriPartial.Authority)=="https://chatgpt.com"&&(enabled64||miraFrame64.IsVisible&&window.IsActive&&MessageBox.Show(window,"Разрешить микрофон Dot?","Dot",MessageBoxButton.YesNo)==MessageBoxResult.Yes);
                e.State=allow?CoreWebView2PermissionState.Allow:CoreWebView2PermissionState.Deny;
            };
            c.NavigationStarting+=(o,e)=>{Uri u;if(DotMatch36(c.Source)&&Uri.TryCreate(e.Uri,UriKind.Absolute,out u)&&u.Host!="chatgpt.com"&&(u.Scheme=="http"||u.Scheme=="https")){e.Cancel=true;if(e.IsUserInitiated)Link623(e.Uri);return;}Stop64();
                if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo.Length!=0){e.Cancel=true;return;}
                if(u.Host=="chatgpt.com"&&(u.AbsolutePath.StartsWith("/c/")||u.AbsolutePath.StartsWith("/dots/")&&!DotMatch36(e.Uri)))e.Cancel=true;
            };
            c.SourceChanged+=(o,e)=>{if(!DotMatch36(c.Source)){Stop64();dotName620="";dotOpen620.Content=DotTitle620;}next620=DateTime.MinValue;};
        InstallEmojiRoutesV4(c);
        c.DOMContentLoaded+=(o,e)=>{var pickerReady20261224=InstallEmojiPicker20261223(c);};
        c.NavigationCompleted+=async(o,e)=>{if(e.IsSuccess){await Name620();await ApplyEmoji20261223(c);await InstallEmojiPicker20261223(c);}};
            c.ProcessFailed+=(o,e)=>{Stop64();Note64("Сбой вкладки Dot. Откройте её снова.");};
            if(!show)Hide64();
            c.Navigate(miraUrl64);
            timer64=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(950)};
            timer64.Tick+=async(o,e)=>await Tick64();timer64.Start();
        }catch{Stop64();Note64("Не удалось открыть профиль Dot.");if(mira64!=null)mira64.Dispose();if(miraFrame64!=null)display.Children.Remove(miraFrame64);mira64=null;}
        finally{opening64=false;}
    }
    string FinishPattern67(){return finish67=="стоп"?"стоп|stop":finish67.Replace("е","[её]").Replace(" ",@"[\s,;:.!?…—–-]+");}
    async Task<string> Probe64(string action){
        if(stopping||mira64==null||mira64.CoreWebView2==null||!DotMatch36(mira64.CoreWebView2.Source))return "outside";
        var task=mira64.CoreWebView2.ExecuteScriptAsync(@"(action=>{
if(location.href!=="+new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(mira64.CoreWebView2.Source)+@")return 'outside';
const visible=n=>n&&n.getClientRects().length&&getComputedStyle(n).visibility!=='hidden';
const buttons=Array.from(document.querySelectorAll('button')).filter(visible);
const by=names=>{const a=buttons.filter(b=>names.includes((b.getAttribute('aria-label')||b.title||b.textContent||'').trim()));return a.length===1?a[0]:null};
const mic=by(['Диктовать','Dictate']),cancel=by(['Отменить диктовку','Cancel dictation']),stop=by(['Остановить диктовку','Stop dictation']),send=by(['Отправить','Send','Send message','Отправить сообщение']);
const ok=b=>b&&!b.disabled&&b.getAttribute('aria-disabled')!=='true';
if(!buttons.some(b=>/^(Открыть профиль .+|Open .+ profile)$/i.test(b.ariaLabel||''))&&!by(['Диктовать','Dictate','Остановить диктовку','Stop dictation'])&&!document.querySelector('#prompt-textarea'))return 'outside';
if(cancel&&stop){
 if(action==='cancel'&&ok(cancel)){cancel.click();return 'cancelled'}
 if(action==='send'){
 if(!ok(stop))return 'blocked';
 stop.click();return 'finishing'}
 return 'recording'
}
if(action==='finish'){
 if(stop||cancel||!ok(send))return 'pending';
 const editors=Array.from(document.querySelectorAll('.ProseMirror[contenteditable=true],#prompt-textarea,textarea,[contenteditable=true][role=textbox]')).filter(e=>visible(e)&&!e.closest('[aria-hidden=true]'));
 const box=editors.sort((a,b)=>Math.abs(a.getBoundingClientRect().bottom-send.getBoundingClientRect().bottom)-Math.abs(b.getBoundingClientRect().bottom-send.getBoundingClientRect().bottom))[0];
 if(!box||Math.abs(box.getBoundingClientRect().bottom-send.getBoundingClientRect().bottom)>200)return 'pending';
 const read=()=>('value' in box?box.value:box.innerText).trim();
 const raw=read(),memo=window.__neonaFinish66;
 if(memo){
  delete window.__neonaFinish66;
  if(box!==memo.box||raw!==memo.clean||!raw)return 'changed';
  send.click();return 'clicked'
 }
 const tail=/(?:^|[\s,;:!?.…—–-])(?:"+FinishPattern67()+@")[\s.!?,;:…»”]*$/iu;
 if(!tail.test(raw))return 'pending';
 const clean=raw.replace(/(?:"+FinishPattern67()+@")[\s.!?,;:…»”]*$/iu,'').trimEnd().replace(/[,;:—–-]+$/,'').trimEnd();
 if(tail.test(clean))return 'changed';
 if(box instanceof HTMLTextAreaElement){
 Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype,'value').set.call(box,clean);
 box.dispatchEvent(new Event('input',{bubbles:true}))
 }else if(box.isContentEditable){
 box.focus({preventScroll:true});
 const range=document.createRange();range.selectNodeContents(box);
 const sel=getSelection();sel.removeAllRanges();sel.addRange(range);
 document.execCommand(clean?'insertText':'delete',false,clean)
 }else return 'changed';
 if(read()!==clean)return 'changed';
 if(!clean)return 'empty';
 window.__neonaFinish66={box,clean};return 'edited'
}
if(!ok(mic))return 'unready';
if(action==='start'){
 const editors=Array.from(document.querySelectorAll('.ProseMirror[contenteditable=true],#prompt-textarea,textarea,[contenteditable=true][role=textbox]')).filter(e=>visible(e)&&getComputedStyle(e).visibility==='visible'&&!e.closest('[aria-hidden=true]'));
 const box=editors.sort((a,b)=>Math.abs(a.getBoundingClientRect().bottom-mic.getBoundingClientRect().bottom)-Math.abs(b.getBoundingClientRect().bottom-mic.getBoundingClientRect().bottom))[0];
 if(!box)return 'noeditor';
 if((box.value||box.textContent||'').replace(/[\s\u200B-\u200D\uFEFF]/g,''))return 'draft';
 if(ok(send))return 'pending';
 delete window.__neonaFinish66;mic.click();return 'starting'}
return 'idle'
})("+json.Serialize(action)+")");
        if(await Task.WhenAny(task,Task.Delay(3000))!=task)return "timeout";
        return json.Deserialize<string>(await task);
    }
    void Stop64(){
        epoch64++;phase64="off";var p=listener64;listener64=null;
        if(p!=null){try{p.StandardInput.Close();if(!p.HasExited)p.Kill();}catch{}p.Dispose();}
    }
    async Task Cancel64(){
        if(phase64=="record"||phase64=="starting"){
            phase64="cancelling";try{await Probe64("cancel");}catch{}
        }
    }
    void Mode64(string mode,string text){
        phase64=mode;since64=DateTime.UtcNow;Note64(text);
        if(listener64!=null){listener64.StandardInput.WriteLine(mode);listener64.StandardInput.Flush();}
    }
    void Launch64(){
        int mark=++epoch64;
        phase64="loading";since64=DateTime.UtcNow;Note64("Загружаю локальное распознавание…");
        var si=new System.Diagnostics.ProcessStartInfo(Bundle(@"runtime\python.exe"),"-I -u \""+Path.Combine(miraBase64,"listen67.py")+"\" \""+phrase64+"\" \""+finish67+"\""){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=miraBase64};
        var p=new System.Diagnostics.Process{StartInfo=si};listener64=p;
        p.OutputDataReceived+=(o,e)=>{var data=e.Data;if(data!=null&&!stopping)window.Dispatcher.BeginInvoke(new Action(async()=>await Command64(mark,data)));};
        p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
    }
    async Task Command64(int mark,string command){
        if(mark!=epoch64||!enabled64||stopping)return;
        try{
            if(command=="ready"&&phase64=="loading"){Mode64("wait","Слушаю · «"+phrase64+"»");return;}
            if(command=="vocabulary"||command=="phrase"||command.StartsWith("error:")){
                Enable64(false);Note64(command=="vocabulary"?"Слово не найдено. Измените фразу.":"Ошибка микрофона или распознавания.");return;
            }
            if(command=="wake"&&phase64=="wait"){
                phase64="starting";since64=DateTime.UtcNow;
                string result=await Probe64("start");if(mark!=epoch64)return;
                if(result=="starting"){Note64("Включаю диктовку…");return;}
                Mode64("wait",result=="draft"?"В поле Dot есть текст.":result=="noeditor"?"Не нашёл редактор Dot.":result=="pending"?"Уже есть вложение или текст для отправки.":"Диктовка сейчас недоступна.");return;
            }
            if(command=="stop"&&phase64=="record"){
                phase64="sending";since64=DateTime.UtcNow;
                string r=await Probe64("send");if(mark!=epoch64)return;
                if(r=="finishing"){
                    Note64("Убираю команду «"+finish67+"»…");
                    for(int i=0;i<24;i++){
                        await Task.Delay(500);
                        if(mark!=epoch64||!enabled64||stopping)return;
                        r=await Probe64("finish");
                        if(mark!=epoch64)return;
                        if(r=="clicked"){Mode64("wait","Слушаю · «"+phrase64+"»");return;}
                        if(r=="empty"){Mode64("wait","Только команда · слушаю");return;}
                        if(r!="pending"&&r!="edited")break;
                    }
                    Mode64("wait","Не отправил · проверьте текст в Dot");return;
                }
                if(r=="blocked"){Mode64("record","Отправка недоступна. Повторите «"+finish67+"».");return;}
                Stop64();Note64("Не удалось подтвердить запись.");return;
            }
        }catch{Stop64();Note64("Сбой команды. Проверяю Dot.");}
    }
    async Task Tick64(){
        if(!stopping&&!opening64&&DateTime.UtcNow>=next620){next620=DateTime.UtcNow.AddSeconds(dotName620.Length==0?2:15);var refresh620=Name620();}
        if(ticking64||stopping||opening64||!enabled64)return;
        ticking64=true;
        try{
            int m=epoch64;string phase=phase64;
            string state=await Probe64("check");
            if(m!=epoch64||phase!=phase64||!enabled64||phase=="sending")return;
            if(state=="outside"||state=="timeout"||state=="unready"&&phase!="starting"&&phase!="sending"){
                if(listener64!=null)Stop64();Note64("Нет доступа к диктовке · откройте Dot");return;}
            if(listener64==null){if(state=="idle")Launch64();else Note64("Ручная диктовка · голос на паузе");return;}
            double age=(DateTime.UtcNow-since64).TotalSeconds;
            if(listener64.HasExited||phase=="loading"&&age>50){await Cancel64();Enable64(false);Note64("Слушатель остановлен. Проверьте микрофон и фразу.");return;}
            if(phase=="starting"){
                if(state=="recording")Mode64("record","Dot записывает · скажите «"+finish67+"»");
                else if(age>10){await Cancel64();Stop64();Note64("Диктовка не запустилась.");}
            }else if(phase=="record"){
                if(state!="recording")Mode64("wait","Слушаю · «"+phrase64+"»");
                else if(age>300){await Cancel64();Stop64();Note64("Лимит записи · отменено.");}
            }else if(phase=="sending"){
                if(state=="idle")Mode64("wait","Слушаю · «"+phrase64+"»");
                else if(age>12){Enable64(false);Note64("Проверьте отправку в Dot. Повтора не будет.");}
            }else if(phase=="wait"&&state=="recording"){Stop64();Note64("Ручная диктовка · голос на паузе");}
        }catch{Stop64();Note64("Не удалось проверить Dot.");}finally{ticking64=false;}
    }

    private void Select(string key)
    {
        if(!views.ContainsKey(key))throw new ArgumentException("Unknown service+role");
        Hide64();selected=key;
        activeWorkspace="";
        RenderWorkspaceGroups();RenderWorkspaceTabs();
        if(ownerAddress!=null)ownerAddress.Text="";
        HideMoveTargets();RefreshNavigationButtons();
        foreach(var pair in frames)
            {
                 var f=pair.Value;
                 if(pair.Key==key){f.Margin=new Thickness(0);f.Width=f.Height=Double.NaN;f.HorizontalAlignment=HorizontalAlignment.Stretch;f.VerticalAlignment=VerticalAlignment.Stretch;f.Opacity=1;f.IsHitTestVisible=true;Panel.SetZIndex(f,0);}
                 f.Visibility=pair.Key==key?Visibility.Visible:Visibility.Collapsed;
             }
        if(chatFrame!=null)chatFrame.Visibility=Visibility.Collapsed;
        foreach(var tab in publicAgentTabs.Values)AgentTabVisibility(tab,false);
        foreach(var tab in regularTabs.Values)tab.Frame.Visibility=Visibility.Collapsed;
        currentRegular="";
        if(summary!=null)
            summary.Text="Активен: "+key+"  ·  профили WebView2 независимы";
    }

    // ─────────────── 6.4: Native ChatPins sidebar ───────────────

    private void BuildNativePins(Grid main)
    {
        nativePinsPanel=new Border {
            Background=new SolidColorBrush(Color.FromRgb(32,45,65)),
            Padding=new Thickness(12,14,12,10),
            Visibility=Visibility.Collapsed
        };
        Grid.SetColumn(nativePinsPanel,1);
        main.Children.Add(nativePinsPanel);
        Grid layout=new Grid();
        layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        StackPanel top=new StackPanel();
        top.Children.Add(Text("ChatPins",19,White,true));
        top.Children.Add(Text("Закладки из принятого SQLite, без копии",10,Muted));
        pinSearch=new TextBox{
            Margin=new Thickness(0,12,0,0),Padding=new Thickness(7,6,7,6)
        };
        pinSearch.TextChanged+=(sender,args)=>RefreshPinSearch();
        top.Children.Add(pinSearch);
        top.Children.Add(Text("Поиск: название, заметка или папка",10,Muted));
        Grid.SetRow(top,0);layout.Children.Add(top);

        pinsList=new ListBox{
            Background=new SolidColorBrush(Color.FromRgb(23,36,55)),
            Foreground=White,BorderThickness=new Thickness(0),
            Margin=new Thickness(0,12,0,9)
        };
        pinsList.SelectionChanged+=(sender,args)=>{
            if(pinsRendering)return;
            ListBoxItem picked=pinsList.SelectedItem as ListBoxItem;
            if(picked!=null && picked.Tag is string)
                SelectNativePin((string)picked.Tag);
        };
        Grid.SetRow(pinsList,1);layout.Children.Add(pinsList);
        StackPanel editor=new StackPanel();
        editor.Children.Add(Text("Название",11,Muted));
        editPinTitle=new TextBox{Margin=new Thickness(0,3,0,8),
                                Padding=new Thickness(7,6,7,6),MaxLength=180};
        editor.Children.Add(editPinTitle);
        editor.Children.Add(Text("Заметка",11,Muted));
        editPinNote=new TextBox{Margin=new Thickness(0,3,0,8),
                               Padding=new Thickness(7,6,7,6),MaxLength=2500,
                               AcceptsReturn=true,Height=74,
                               TextWrapping=TextWrapping.Wrap,
                               VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        editor.Children.Add(editPinNote);
        savePinEdit=new NeonaButton617 {
            Content="Изменить закладку",
            Padding=new Thickness(8,7,8,7),
            Background=new SolidColorBrush(Color.FromRgb(54,113,159)),
            Foreground=White,BorderThickness=new Thickness(0),
            Margin=new Thickness(0,3,0,6)
        };
        savePinEdit.Click+=(sender,args)=>EmitPinsEdit();
        editor.Children.Add(savePinEdit);
        Button openButton=new NeonaButton617 {
            Content="Открыть закреп",
            Padding=new Thickness(8,7,8,7),
            Foreground=White,BorderThickness=new Thickness(0),
            Background=new SolidColorBrush(Color.FromRgb(59,89,116)),
            Margin=new Thickness(0,2,0,6)
        };
        openButton.Click+=(sender,args)=>{
            if(pinsItems.ContainsKey(selectedPin))
                Emit(new Dictionary<string,object>{
                    {"event","pins-ui"},{"action","open"},{"id",selectedPin}
                });
        };
        openPinButton=openButton;
        editor.Children.Add(openButton);
        pinsFeedback=Text("Нет выбранной закладки",11,Muted);
        editor.Children.Add(pinsFeedback);
        Grid.SetRow(editor,2);layout.Children.Add(editor);
        nativePinsPanel.Child=layout;
    }

    private void TogglePins()
    {
        if(plannerShown)
        {
            plannerShown=false;
            nativePlannerPanel.Visibility=Visibility.Collapsed;
            plannerToggle.Content="Показать планировщик";
        }
        pinsShown=!pinsShown;
        nativePinsPanel.Visibility=pinsShown?Visibility.Visible:Visibility.Collapsed;
        pinsColumn.Width=new GridLength(pinsShown?306:0);
        pinsToggle.Content=pinsShown?"Скрыть ChatPins":"Показать ChatPins";
    }

    private void TogglePlanner()
    {
        if(pinsShown)
        {
            pinsShown=false;
            nativePinsPanel.Visibility=Visibility.Collapsed;
            pinsToggle.Content="Показать ChatPins";
        }
        plannerShown=!plannerShown;
        nativePlannerPanel.Visibility=plannerShown?Visibility.Visible:Visibility.Collapsed;
        pinsColumn.Width=new GridLength(plannerShown?340:0);
        plannerToggle.Content=plannerShown?"Скрыть планировщик":"Показать планировщик";
    }

    private void RefreshPinSearch()
    {
        if(pinsList==null || pinSearch==null)return;
        string search=(pinSearch.Text??"").Trim();
        bool wasRendering=pinsRendering;
        pinsRendering=true;
        try
        {
            pinsList.Items.Clear();
            foreach(string id in pinOrder)
            {
                Dictionary<string,object> item;
                if(!pinsItems.TryGetValue(id,out item))continue;
                string folderId=item.ContainsKey("folderId")?
                                Convert.ToString(item["folderId"]):"";
                string folderName=pinsFolders.ContainsKey(folderId)?
                                  pinsFolders[folderId]:"";
                string title=Convert.ToString(item["title"]);
                string note=item.ContainsKey("note")?
                            Convert.ToString(item["note"]):"";
                if(search.Length>0 &&
                   title.IndexOf(search,StringComparison.OrdinalIgnoreCase)<0 &&
                   note.IndexOf(search,StringComparison.OrdinalIgnoreCase)<0 &&
                   folderName.IndexOf(search,StringComparison.OrdinalIgnoreCase)<0)
                    continue;
                string caption=title+(folderName.Length>0?"  ["+folderName+"]":"");
                pinsList.Items.Add(new ListBoxItem {
                    Content=caption,Tag=id,Padding=new Thickness(5,7,5,7)
                });
            }
            foreach(object obj in pinsList.Items)
            {
                ListBoxItem row=obj as ListBoxItem;
                if(row!=null && Convert.ToString(row.Tag)==selectedPin)
                {
                    pinsList.SelectedItem=row;
                    break;
                }
            }
        }
        finally{pinsRendering=wasRendering;}
    }

    private void SelectNativePin(string itemId)
    {
        Dictionary<string,object> item;
        if(!pinsItems.TryGetValue(itemId,out item))return;
        selectedPin=itemId;
        editPinTitle.Text=Convert.ToString(item["title"]);
        editPinNote.Text=Convert.ToString(item["note"]);
        pinsFeedback.Text="Выбран: "+itemId;
    }

    private void EmitPinsEdit()
    {
        if(!pinsItems.ContainsKey(selectedPin))
        {
            pinsFeedback.Text="Сначала выбери закладку";
            return;
        }
        Emit(new Dictionary<string,object>{
            {"event","pins-ui"},{"action","edit"},{"id",selectedPin},
            {"title",editPinTitle.Text},{"note",editPinNote.Text}
        });
    }

    private void RenderPins(Dictionary<string,object> state)
    {
        object itemContainer;
        if(!state.TryGetValue("items",out itemContainer))
            throw new InvalidOperationException("ChatPins missing items");
        var collection=itemContainer as System.Collections.IEnumerable;
        if(collection==null)
            throw new InvalidOperationException("ChatPins items malformed");
        pinsRendering=true;
        try
        {
            string previous=selectedPin;
            pinsItems.Clear();
            pinOrder.Clear();
            pinsFolders.Clear();
            pinsList.Items.Clear();
            object foldersRaw;
            if(state.TryGetValue("folders",out foldersRaw))
            {
                var folders=foldersRaw as System.Collections.IEnumerable;
                if(folders!=null)
                foreach(object rawFolder in folders)
                {
                    var folder=rawFolder as Dictionary<string,object>;
                    if(folder!=null && folder.ContainsKey("id") && folder.ContainsKey("name"))
                        pinsFolders[Convert.ToString(folder["id"])]=
                            Convert.ToString(folder["name"]);
                }
            }
            foreach(object rawItem in collection)
            {
                Dictionary<string,object> item=rawItem as Dictionary<string,object>;
                if(item==null || !item.ContainsKey("id") || !item.ContainsKey("title"))
                    throw new InvalidOperationException("ChatPins item malformed");
                string id=Convert.ToString(item["id"]);
                if(id.Length<1 || id.Length>256 || pinsItems.ContainsKey(id))
                    throw new InvalidOperationException("ChatPins duplicate ID");
                pinsItems[id]=item;
                pinOrder.Add(id);
            }
            selectedPin=pinsItems.ContainsKey(previous)?previous:"";
            RefreshPinSearch();
            pinsRevision++;
        }
        finally {pinsRendering=false;}
        if(pinsItems.ContainsKey(selectedPin))SelectNativePin(selectedPin);
        else
        {
            editPinTitle.Text="";
            editPinNote.Text="";
            pinsFeedback.Text="Закладок: "+pinsItems.Count;
        }
    }

    // ─────────────── Native planner / accepted Stage4 Pinger ───────────────

    private Button PlannerButton(string title)
    {
        return new NeonaButton617{
            Content=title,
            Padding=new Thickness(7,7,7,7),
            Margin=new Thickness(0,3,0,3),
            Background=new SolidColorBrush(Color.FromRgb(53,91,125)),
            Foreground=White,BorderThickness=new Thickness(0)
        };
    }

    private TextBox PlannerField(StackPanel group,string caption,string value="")
    {
        group.Children.Add(Text(caption,11,Muted));
        TextBox box=new TextBox{
            Text=value,Padding=new Thickness(6,5,6,5),
            Margin=new Thickness(0,3,0,8)
        };
        group.Children.Add(box);
        return box;
    }

    private void BuildNativePlanner(Grid main)
    {
        nativePlannerPanel=new Border{
            Background=new SolidColorBrush(Color.FromRgb(30,46,65)),
            Padding=new Thickness(12,12,12,9),
            Visibility=Visibility.Collapsed
        };
        Grid.SetColumn(nativePlannerPanel,1);
        main.Children.Add(nativePlannerPanel);
        Grid layout=new Grid();
        layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(165)});
        layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        StackPanel top=new StackPanel();
        top.Children.Add(Text("Планировщик",18,White,true));
        top.Children.Add(Text("Только локальные задания · Pinger 0.4.1",11,Muted));
        plannerStatus=Text("Загрузка тестовой очереди...",11,Accent);
        plannerStatus.Margin=new Thickness(0,7,0,0);
        top.Children.Add(plannerStatus);
        Grid.SetRow(top,0);layout.Children.Add(top);

        plannerList=new ListBox{
            Background=new SolidColorBrush(Color.FromRgb(20,36,55)),
            Foreground=White,BorderThickness=new Thickness(0),
            Margin=new Thickness(0,9,0,8)
        };
        plannerList.SelectionChanged+=(sender,args)=>{
            if(plannerRendering)return;
            ListBoxItem selected=plannerList.SelectedItem as ListBoxItem;
            if(selected!=null && selected.Tag is string)
                SelectPlannerTask((string)selected.Tag);
        };
        Grid.SetRow(plannerList,1);layout.Children.Add(plannerList);

        ScrollViewer editScroll=new ScrollViewer{
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled
        };
        StackPanel editor=new StackPanel();
        Button newButton=PlannerButton("Новая задача");
        newButton.Click+=(sender,args)=>ResetPlannerEditor();
        editor.Children.Add(newButton);
        plannerName=PlannerField(editor,"Название","Локальный тест");
        editor.Children.Add(Text("Режим расписания",11,Muted));
        plannerMode=new ComboBox{Margin=new Thickness(0,3,0,8),Padding=new Thickness(5)};
        foreach(string mode in new string[]{
            "daily","weekly","monthly","yearly",
            "weekdays","monthdays","dates","interval"
        })plannerMode.Items.Add(mode);
        plannerMode.SelectedItem="daily";
        editor.Children.Add(plannerMode);
        plannerTimes=PlannerField(editor,"Время (через запятую)","11:00");
        plannerExtras=PlannerField(editor,
            "Параметры режима JSON (weekday, monthDay, intervalValue...)",
            "{}");
        plannerExtras.Height=45;
        plannerExtras.TextWrapping=TextWrapping.Wrap;
        plannerTemplate=PlannerField(editor,"Шаблон тестового сообщения","NEONA TEST {datetime}");
        plannerEnabled=new CheckBox{
            Content="Включено",IsChecked=true,Foreground=White,
            Margin=new Thickness(0,3,0,6)
        };
        editor.Children.Add(plannerEnabled);
        plannerSaveButton=PlannerButton("Сохранить задачу");
        plannerSaveButton.Click+=(sender,args)=>EmitPlannerSave();
        editor.Children.Add(plannerSaveButton);
        plannerToggleTaskButton=PlannerButton("Пауза / включить");
        plannerToggleTaskButton.Click+=(sender,args)=>EmitPlannerToggle();
        editor.Children.Add(plannerToggleTaskButton);
        plannerManualButton=PlannerButton("Запустить сейчас на заглушке");
        plannerManualButton.Click+=(sender,args)=>EmitPlannerManual();
        editor.Children.Add(plannerManualButton);
        plannerTickButton=PlannerButton("Один тестовый тик");
        plannerTickButton.Click+=(sender,args)=>{
            Emit(new Dictionary<string,object>{
                {"event","planner-ui"},{"action","tick"}
            });
        };
        editor.Children.Add(plannerTickButton);
        plannerFeedback=Text("Создавай только синтетические задачи.",11,Muted);
        editor.Children.Add(plannerFeedback);
        editor.Children.Add(Text(
            "«Отправлено» означает принятие HTTP заглушкой, НЕ подтверждение выполнения. "
            +"«Подтверждено» — только по отдельному receipt.",10,Muted));
        editScroll.Content=editor;
        Grid.SetRow(editScroll,2);layout.Children.Add(editScroll);
        nativePlannerPanel.Child=layout;
    }

    private void ResetPlannerEditor()
    {
        selectedTask="";
        plannerRendering=true;
        try {
            plannerList.SelectedItem=null;
            plannerName.Text="Локальный тест";
            plannerMode.SelectedItem="daily";
            plannerTimes.Text="11:00";
            plannerExtras.Text="{}";
            plannerTemplate.Text="NEONA TEST {datetime}";
            plannerEnabled.IsChecked=true;
        } finally {plannerRendering=false;}
        plannerFeedback.Text="Новая тестовая задача";
    }

    private void SelectPlannerTask(string id)
    {
        Dictionary<string,object> task;
        if(!plannerTasks.TryGetValue(id,out task))return;
        selectedTask=id;
        plannerRendering=true;
        try
        {
            plannerName.Text=Convert.ToString(task["name"]);
            Dictionary<string,object> schedule=
                task["schedule"] as Dictionary<string,object>;
            if(schedule==null)throw new InvalidOperationException("Bad schedule");
            plannerMode.SelectedItem=Convert.ToString(schedule["mode"]);
            object timesRaw=schedule["times"];
            var array=timesRaw as System.Collections.IEnumerable;
            List<string> times=new List<string>();
            if(array!=null)foreach(object t in array)
                times.Add(Convert.ToString(t));
            plannerTimes.Text=String.Join(",",times);
            Dictionary<string,object> extra=new Dictionary<string,object>(schedule);
            extra.Remove("mode");extra.Remove("times");
            plannerExtras.Text=json.Serialize(extra);
            plannerTemplate.Text=Convert.ToString(task["template"]);
            plannerEnabled.IsChecked=Convert.ToBoolean(task["enabled"]);
            plannerFeedback.Text=Convert.ToString(task["latest_status_label"]);
        }
        finally{plannerRendering=false;}
    }

    private Dictionary<string,object> PlannerScheduleFromUI()
    {
        Dictionary<string,object> result;
        try {
            result=json.Deserialize<Dictionary<string,object>>(plannerExtras.Text);
        } catch {throw new ArgumentException("Некорректный JSON параметров");}
        if(result==null)throw new ArgumentException("Параметры должны быть JSON-объектом");
        string mode=plannerMode.SelectedItem as string;
        if(String.IsNullOrEmpty(mode))
            throw new ArgumentException("Выбери режим");
        List<string> times=new List<string>();
        foreach(string raw in plannerTimes.Text.Split(','))
            if(raw.Trim().Length>0)times.Add(raw.Trim());
        result["mode"]=mode;
        result["times"]=times;
        return result;
    }

    private void EmitPlannerSave()
    {
        try
        {
            string name=plannerName.Text;
            string template=plannerTemplate.Text;
            if(String.IsNullOrWhiteSpace(name) || name.Length>120 ||
               String.IsNullOrWhiteSpace(template) || template.Length>3000)
                throw new ArgumentException("Заполни корректные название и шаблон");
            Emit(new Dictionary<string,object>{
                {"event","planner-ui"},{"action","save"},
                {"task_id",selectedTask},{"name",name},{"template",template},
                {"schedule",PlannerScheduleFromUI()},
                {"enabled",plannerEnabled.IsChecked==true}
            });
        }
        catch(Exception ex){plannerFeedback.Text=ex.Message;}
    }

    private void EmitPlannerToggle()
    {
        if(!plannerTasks.ContainsKey(selectedTask))return;
        bool enable=!Convert.ToBoolean(plannerTasks[selectedTask]["enabled"]);
        Emit(new Dictionary<string,object>{
            {"event","planner-ui"},{"action","toggle"},
            {"task_id",selectedTask},{"enabled",enable}
        });
    }

    private void EmitPlannerManual()
    {
        if(!plannerTasks.ContainsKey(selectedTask))
        {
            plannerFeedback.Text="Выбери задачу";
            return;
        }
        Emit(new Dictionary<string,object>{
            {"event","planner-ui"},{"action","manual"},
            {"task_id",selectedTask}
        });
    }

    private void RenderPlanner(Dictionary<string,object> state)
    {
        object collectionRaw;
        if(!state.TryGetValue("tasks",out collectionRaw))
            throw new ArgumentException("Planner tasks missing");
        var collection=collectionRaw as System.Collections.IEnumerable;
        if(collection==null)throw new ArgumentException("Planner tasks malformed");
        plannerRendering=true;
        try
        {
            string old=selectedTask;
            plannerTasks.Clear();
            plannerOrder.Clear();
            plannerList.Items.Clear();
            foreach(object rawItem in collection)
            {
                var task=rawItem as Dictionary<string,object>;
                if(task==null || !task.ContainsKey("id") || !task.ContainsKey("name"))
                    throw new ArgumentException("Planner item malformed");
                string id=Convert.ToString(task["id"]);
                if(plannerTasks.ContainsKey(id))throw new ArgumentException("Duplicate task ID");
                plannerTasks[id]=task;
                plannerOrder.Add(id);
                bool enabled=Convert.ToBoolean(task["enabled"]);
                string caption=Convert.ToString(task["name"])+"  •  "+
                    (enabled?"Включено":"Пауза")+"\n"+
                    Convert.ToString(task["latest_status_label"]);
                plannerList.Items.Add(new ListBoxItem {
                    Content=caption,Tag=id,Padding=new Thickness(5,7,5,7)
                });
            }
            selectedTask=plannerTasks.ContainsKey(old)?old:"";
            foreach(object item in plannerList.Items)
            {
                var row=item as ListBoxItem;
                if(row!=null && Convert.ToString(row.Tag)==selectedTask)
                {
                    plannerList.SelectedItem=row;
                    break;
                }
            }
        }
        finally{plannerRendering=false;}
        if(plannerTasks.ContainsKey(selectedTask))SelectPlannerTask(selectedTask);
        string message=state.ContainsKey("last_action")?
                       Convert.ToString(state["last_action"]):"";
        var counts=state.ContainsKey("counts")?
            state["counts"] as Dictionary<string,object>:null;
        string pending=counts!=null && counts.ContainsKey("pending_confirmation")?
            Convert.ToString(counts["pending_confirmation"]):"0";
        plannerStatus.Text="Задач: "+plannerTasks.Count+
            " • Ожидают подтверждения: "+pending;
        plannerFeedback.Text=message;
        plannerRevision++;
    }

    private Dictionary<string,object> PlannerSnapshot()
    {
        List<object> tasks=new List<object>();
        foreach(string id in plannerOrder)
        {
            var task=plannerTasks[id];
            tasks.Add(new Dictionary<string,object>{
                {"id",id},{"name",Convert.ToString(task["name"])},
                {"enabled",Convert.ToBoolean(task["enabled"])},
                {"schedule",task["schedule"]},{"template",task["template"]},
                {"latest_status",Convert.ToString(task["latest_status"])},
                {"latest_status_label",Convert.ToString(task["latest_status_label"])}
            });
        }
        return new Dictionary<string,object>{
            {"visible",plannerShown},{"tasks",tasks},
            {"count",plannerTasks.Count},{"selected_id",selectedTask},
            {"revision",plannerRevision},
            {"status_text",plannerStatus==null?"":plannerStatus.Text},
            {"feedback",plannerFeedback==null?"":plannerFeedback.Text},
            {"communication_view_count",views.Count},
            {"chat_view_count",chatInitialized?1:0},
            {"chat_navigation_count",chatNavigationCount},
            {"pins_revision",pinsRevision},{"pins_count",pinsItems.Count}
        };
    }

    private object HandlePlannerRequest(string action,Dictionary<string,object> q)
    {
        if(action=="planner-panel")
        {
            bool visible=q.ContainsKey("visible") && Convert.ToBoolean(q["visible"]);
            if(plannerShown!=visible)TogglePlanner();
            return PlannerSnapshot();
        }
        if(action=="planner-render")
        {
            var state=q.ContainsKey("state")?
                q["state"] as Dictionary<string,object>:null;
            if(state==null)throw new ArgumentException("Planner state missing");
            RenderPlanner(state);
            return PlannerSnapshot();
        }
        if(action=="planner-feedback")
        {
            string msg=q.ContainsKey("message")?Convert.ToString(q["message"]):"";
            plannerFeedback.Text=msg.Length>160?msg.Substring(0,160):msg;
            return PlannerSnapshot();
        }
        if(action=="planner-snapshot")return PlannerSnapshot();
        if(action=="planner-test-edit")
        {
            string task=q.ContainsKey("task_id")?Convert.ToString(q["task_id"]):"";
            if(task.Length>0)SelectPlannerTask(task);
            else ResetPlannerEditor();
            plannerName.Text=Convert.ToString(q["name"]);
            plannerTemplate.Text=Convert.ToString(q["template"]);
            var schedule=q["schedule"] as Dictionary<string,object>;
            if(schedule==null)throw new ArgumentException("Schedule missing");
            plannerMode.SelectedItem=Convert.ToString(schedule["mode"]);
            object timesRaw=schedule.ContainsKey("times")?schedule["times"]:null;
            var array=timesRaw as System.Collections.IEnumerable;
            List<string> times=new List<string>();
            if(array!=null)foreach(object t in array)
                times.Add(Convert.ToString(t));
            plannerTimes.Text=String.Join(",",times);
            Dictionary<string,object> extras=new Dictionary<string,object>(schedule);
            extras.Remove("mode");extras.Remove("times");
            plannerExtras.Text=json.Serialize(extras);
            plannerEnabled.IsChecked=Convert.ToBoolean(q["enabled"]);
            plannerSaveButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return PlannerSnapshot();
        }
        if(action=="planner-test-native-manual")
        {
            string ident=Convert.ToString(q["task_id"]);
            if(!plannerTasks.ContainsKey(ident))throw new ArgumentException("No task");
            SelectPlannerTask(ident);
            plannerManualButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return PlannerSnapshot();
        }
        if(action=="planner-test-native-toggle")
        {
            string ident=Convert.ToString(q["task_id"]);
            if(!plannerTasks.ContainsKey(ident))throw new ArgumentException("No task");
            SelectPlannerTask(ident);
            plannerToggleTaskButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return PlannerSnapshot();
        }
        if(action=="planner-test-native-tick")
        {
            plannerTickButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return PlannerSnapshot();
        }
        throw new ArgumentException("Unknown planner command");
    }

    // ─────────────── Stage 6.6: ordinary LOCAL-only WebView2 tabs ───────────────

    private string RegularUrl(string key)
    {
        if(key!="one" && key!="two")
            throw new UnauthorizedAccessException("Unknown regular test tab");
        return new Uri(new Uri(baseUrl),
            "neona-regular-test/"+key).AbsoluteUri;
    }

    private RegularTab ExistingRegular(string key)
    {
        RegularTab tab;
        if(!regularTabs.TryGetValue(key,out tab))
            throw new UnauthorizedAccessException(
                "Not a known ordinary localhost tab: " + key);
        return tab;
    }

    private async Task<RegularTab> CreateRegular(string key)
    {
        if(!ready || sharedEnvironment==null)
            throw new InvalidOperationException("WPF WebView2 not ready");
        if(key!="one" && key!="two")
            throw new UnauthorizedAccessException("Only two fixed LOCAL tabs");
        if(regularTabs.ContainsKey(key))
            return ExistingRegular(key); // ONE control per key, no duplicate.
        string url=RegularUrl(key);
        RegularTab tab=new RegularTab {
            Key=key,Url=url,Profile="neona-local-regular-"+key,
            Identity="wv2-ordinary-"+generation+"-"+key,
            View=new WebView2(),Busy=false,Leased=false,
            Indeterminate=false,Unknown=true,Pinned=false,
            SafeFixture=false,Navigations=0
        };
        tab.Frame=new Border {Child=tab.View,Visibility=Visibility.Collapsed};
        regularTabs[key]=tab; // identity persists within this WPF generation.
        display.Children.Add(tab.Frame);
        // Only the exact synthetic fixture on the bound localhost port.
        tab.View.NavigationStarting+=(sender,args)=>{
            if(!String.Equals(args.Uri,tab.Url,StringComparison.Ordinal))
            {
                args.Cancel=true;
                tab.Indeterminate=true;
            }
            else tab.Navigations++;
        };
        tab.View.CoreWebView2InitializationCompleted+=(sender,args)=>{
            if(args.IsSuccess && tab.View.CoreWebView2!=null)
            {
                tab.View.CoreWebView2.NewWindowRequested+=(a,b)=>{b.Handled=true;};
                tab.View.CoreWebView2.PermissionRequested+=(a,b)=>{
                    b.State=CoreWebView2PermissionState.Deny;
                };
            }
        };
        try
        {
            // Some WPF WebView2 builds need a visible control to initialize.
            foreach(var pair in frames)pair.Value.Visibility=Visibility.Collapsed;
            chatFrame.Visibility=Visibility.Collapsed;
            foreach(var other in regularTabs.Values)
                other.Frame.Visibility=other.Key==key?
                    Visibility.Visible:Visibility.Collapsed;
            currentRegular=key;
            var options=sharedEnvironment.CreateCoreWebView2ControllerOptions();
            options.ProfileName=tab.Profile;
            options.IsInPrivateModeEnabled=false;
            await tab.View.EnsureCoreWebView2Async(sharedEnvironment,options);
            if(tab.View.CoreWebView2.Profile.ProfileName!=tab.Profile)
                throw new InvalidOperationException("Regular test profile mismatch");
            await NavigateFirst(tab.View,url);
            string proof=await tab.View.CoreWebView2.ExecuteScriptAsync(
                "Boolean(window.__neonaOrdinaryFixture===true && "+
                "document.getElementById('draft') && "+
                "document.body.getAttribute('data-neona-safe')==='yes')");
            tab.SafeFixture=proof=="true";
            tab.Unknown=!tab.SafeFixture;
            if(!tab.SafeFixture)
                throw new UnauthorizedAccessException("Fixture not verifiably safe");
            return tab;
        }
        catch
        {
            // Refuse to treat an incompletely initialized control as
            // sleep-eligible. Do not retry/recreate or silently substitute.
            tab.Unknown=true;
            tab.Indeterminate=true;
            throw;
        }
    }

    private async Task<Dictionary<string,object>> ActivateRegular(string key)
    {
        RegularTab tab=await CreateRegular(key);
        if(tab.Transition)
            throw new InvalidOperationException("Regular tab has pending operation");
        if(tab.Indeterminate || tab.Unknown || !tab.SafeFixture)
            throw new UnauthorizedAccessException("Regular tab status unsafe");
        if(tab.Sleeping || tab.View.CoreWebView2.IsSuspended)
            await WakeRegular(key);
        if(!String.Equals(tab.View.CoreWebView2.Source,tab.Url,
                          StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Regular tab URL changed");
        foreach(var pair in frames)pair.Value.Visibility=Visibility.Collapsed;
        chatFrame.Visibility=Visibility.Collapsed;
        foreach(var other in regularTabs.Values)
            other.Frame.Visibility=other.Key==key?
                Visibility.Visible:Visibility.Collapsed;
        currentRegular=key;
        if(summary!=null)
            summary.Text="Обычная ТЕСТОВАЯ вкладка "+key+
                " · работающие вкладки не усыпляются";
        return RegularState(tab);
    }

    private void CheckRegularSuspendEligibility(RegularTab tab,bool ownsTransition)
    {
        if((tab.Transition && !ownsTransition) ||
           (!tab.Transition && ownsTransition) ||
           !tab.SafeFixture || tab.Unknown || tab.Indeterminate ||
           tab.Busy || tab.Leased || tab.Pinned ||
           tab.Frame.Visibility==Visibility.Visible ||
           currentRegular==tab.Key || tab.View.IsVisible ||
           tab.View.CoreWebView2==null ||
           !String.Equals(tab.View.CoreWebView2.Source,tab.Url,
                          StringComparison.Ordinal) ||
           !String.Equals(tab.View.CoreWebView2.Profile.ProfileName,tab.Profile,
                          StringComparison.Ordinal) ||
           tab.Navigations!=1)
            throw new UnauthorizedAccessException(
                "Not eligible: protected/active/leased/unknown/tab moved");
    }

    private async Task<Dictionary<string,object>> SuspendRegular(string key)
    {
        RegularTab tab=ExistingRegular(key);
        // Dispatcher is single-threaded ONLY UNTIL the first await. Reserve
        // the exclusive transition before any async preflight. A second call
        // cannot sneak in while ExecuteScriptAsync has yielded the dispatcher.
        CheckRegularSuspendEligibility(tab,false);
        if(tab.Sleeping || tab.View.CoreWebView2.IsSuspended)
            return new Dictionary<string,object>{{"suspended",true},
                {"already",true},{"state",RegularState(tab)}};
        tab.Transition=true;
        try
        {
            // The document read yields WPF's dispatcher. The gate below
            // deliberately holds the gap AFTER that first read, so concurrent
            // RPCs can mutate flags/URL/view while preflight is unfinished.
            const string liveProbe=
                "Boolean(window.__neonaOrdinaryFixture===true && "+
                "window.__neonaBusy===false && "+
                "document.body.dataset.neonaSafe==='yes')";
            string firstLive=await tab.View.CoreWebView2.ExecuteScriptAsync(liveProbe);
            // LOCAL deterministic race fixture ONLY. Real pages never gate.
            TaskCompletionSource<bool> gate=tab.TestPreflightGate;
            if(gate!=null)
            {
                tab.TestPreflightWaiting=true;
                await gate.Task;
                tab.TestPreflightWaiting=false;
            }
            // Fresh page evidence as well: don't trust a JS snapshot taken
            // before a concurrent task started working on the page.
            string live=await tab.View.CoreWebView2.ExecuteScriptAsync(liveProbe);

            // ALL exclusions repeated after EVERY awaited preflight step:
            // same tab/profile/URL/nav count and hidden, unleased, idle,
            // unpinned, known state. No await between here and TrySuspend.
            CheckRegularSuspendEligibility(tab,true);
            if(firstLive!="true" || live!="true")
                throw new UnauthorizedAccessException(
                    "Page busy or live status unknown after preflight");

            bool ok;
            try
            {
                tab.SuspendApiCalls++;
                ok=await tab.View.CoreWebView2.TrySuspendAsync();
            }
            catch(Exception ex)
            {
                tab.Indeterminate=true;
                throw new InvalidOperationException(
                    "WebView2 suspend was not proven; refused",ex);
            }
            tab.Sleeping=ok && tab.View.CoreWebView2.IsSuspended;

            // Busy/lease/visibility can also change while the native API is
            // pending. If so, fail closed and resume the SAME controller.
            if(tab.Sleeping)
            {
                try{CheckRegularSuspendEligibility(tab,true);}
                catch
                {
                    try
                    {
                        tab.View.CoreWebView2.Resume();
                        tab.Sleeping=tab.View.CoreWebView2.IsSuspended;
                    }
                    catch{tab.Indeterminate=true;throw;}
                    if(tab.Sleeping)tab.Indeterminate=true;
                    throw new UnauthorizedAccessException(
                        "Tab eligibility changed during native suspend");
                }
            }
            return new Dictionary<string,object>{
                {"suspended",tab.Sleeping},
                {"reason",tab.Sleeping?"WebView2 TrySuspendAsync":
                    "WebView2 refused suspend; no fallback or reload"},
                {"state",RegularState(tab)}
            };
        }
        finally
        {
            // Also covers gate cancellation, busy JS, changed URL/lease,
            // runtime refusal and exceptions. No stale transition locks.
            tab.TestPreflightWaiting=false;
            tab.Transition=false;
        }
    }

    private async void RunSyntheticPreflightRace(RegularTab tab)
    {
        await RunUiWork(()=>RunSyntheticPreflightRaceCore(tab));
    }

    private async Task RunSyntheticPreflightRaceCore(RegularTab tab)
    {
        try
        {
            Dictionary<string,object> outcome=await SuspendRegular(tab.Key);
            tab.TestPreflightOutcome=Convert.ToBoolean(outcome["suspended"])?
                                     "suspended":"refused";
        }
        catch(UnauthorizedAccessException)
        {
            tab.TestPreflightOutcome="denied";
        }
        catch(Exception)
        {
            tab.TestPreflightOutcome="error";
        }
    }

    private Task<Dictionary<string,object>> WakeRegular(string key)
    {
        RegularTab tab=ExistingRegular(key);
        // Resume is non-destructive, even if a previous suspend call had
        // an ambiguous outcome. Keep Unknown/Indeterminate fenced from
        // re-activation; allow only an exact-target manual recovery wake.
        if(tab.Transition || tab.View.CoreWebView2==null ||
           !String.Equals(tab.View.CoreWebView2.Source,tab.Url,
                          StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Wake requires exact existing tab");
        if(tab.Sleeping || tab.View.CoreWebView2.IsSuspended)
        {
            // Resume the SAME renderer/controller; no recreation/reload.
            tab.View.CoreWebView2.Resume();
            tab.Sleeping=tab.View.CoreWebView2.IsSuspended;
            if(tab.Sleeping)
                throw new InvalidOperationException("Resume not acknowledged");
        }
        return Task.FromResult(new Dictionary<string,object>{
            {"woken",true},
            {"requires_review",tab.Unknown || tab.Indeterminate},
            {"state",RegularState(tab)}
        });
    }

    private Dictionary<string,object> RegularState(RegularTab tab)
    {
        bool isSuspended=tab.View.CoreWebView2!=null &&
                         tab.View.CoreWebView2.IsSuspended;
        return new Dictionary<string,object>{
            {"key",tab.Key},{"id",tab.Identity},{"profile",tab.Profile},
            {"url",tab.View.CoreWebView2==null?"":tab.View.CoreWebView2.Source},
            {"expected_url",tab.Url},{"navigation_count",tab.Navigations},
            {"visible",tab.Frame.Visibility==Visibility.Visible},
            {"active",currentRegular==tab.Key},
            {"safe_fixture",tab.SafeFixture},
            {"busy",tab.Busy},{"leased",tab.Leased},
            {"indeterminate",tab.Indeterminate},
            {"unknown",tab.Unknown},{"pinned",tab.Pinned},
            {"transition",tab.Transition},
            {"test_preflight_waiting",tab.TestPreflightWaiting},
            {"test_preflight_outcome",tab.TestPreflightOutcome},
            {"suspend_api_calls",tab.SuspendApiCalls},
            {"suspended",isSuspended},
            {"regular_count",regularTabs.Count},
            {"communication_count",views.Count},
            {"chat_view_count",chatInitialized?1:0},
            {"chatpins_revision",pinsRevision},{"planner_revision",plannerRevision}
        };
    }

    private async Task<object> HandleRegularRequest(string action,
                                                     Dictionary<string,object> q)
    {
        string key=q.ContainsKey("key")?Convert.ToString(q["key"]):"";
        if(action=="regular-open")
            return await ActivateRegular(key);
        if(action=="regular-state")
            return RegularState(ExistingRegular(key));
        if(action=="regular-sleep")
            return await SuspendRegular(key);
        if(action=="regular-wake")
            return await WakeRegular(key);
        if(action=="regular-test-preflight-arm")
        {
            RegularTab tab=ExistingRegular(key);
            if(tab.Transition || tab.TestPreflightGate!=null)
                throw new UnauthorizedAccessException("Another preflight exists");
            tab.TestPreflightGate=new TaskCompletionSource<bool>();
            tab.TestPreflightOutcome="armed";
            return RegularState(tab);
        }
        if(action=="regular-test-preflight-start")
        {
            RegularTab tab=ExistingRegular(key);
            if(tab.TestPreflightGate==null || tab.Transition)
                throw new UnauthorizedAccessException("Preflight gate not armed");
            // Synchronously enters SuspendRegular, which MUST reserve
            // Transition before returning control to this dispatcher.
            RunSyntheticPreflightRace(tab);
            if(!tab.Transition)
                throw new InvalidOperationException(
                    "Preflight did not reserve transition before first await");
            return RegularState(tab);
        }
        if(action=="regular-test-preflight-release")
        {
            RegularTab tab=ExistingRegular(key);
            if(tab.TestPreflightGate==null || !tab.TestPreflightWaiting)
                throw new InvalidOperationException("No held preflight");
            TaskCompletionSource<bool> gate=tab.TestPreflightGate;
            tab.TestPreflightGate=null;
            gate.TrySetResult(true);
            return RegularState(tab);
        }
        if(action=="regular-test-preflight-mutate")
        {
            RegularTab tab=ExistingRegular(key);
            if(!tab.Transition || !tab.TestPreflightWaiting)
                throw new InvalidOperationException("Mutation only during preflight");
            string mode=q.ContainsKey("mode")?Convert.ToString(q["mode"]):"";
            // Synthetic counters only, NEVER touch WebView2 Source/Navigate.
            if(mode=="navigation")tab.Navigations=2;
            else if(mode=="url")tab.Url=RegularUrl(
                key=="one"?"two":"one");
            else if(mode=="visible")tab.Frame.Visibility=Visibility.Visible;
            else if(mode=="selected")currentRegular=key;
            else if(mode=="page-busy")
            {
                await tab.View.CoreWebView2.ExecuteScriptAsync(
                    "window.__neonaBusy=true");
            }
            else throw new ArgumentException("Only local test drift");
            return RegularState(tab);
        }
        if(action=="regular-test-preflight-reset")
        {
            RegularTab tab=ExistingRegular(key);
            if(tab.Transition || tab.TestPreflightGate!=null || tab.Sleeping ||
               (tab.View.CoreWebView2!=null &&
                tab.View.CoreWebView2.IsSuspended))
                throw new UnauthorizedAccessException("Cannot reset busy test tab");
            tab.Navigations=1;
            tab.Url=RegularUrl(key);
            tab.Frame.Visibility=Visibility.Collapsed;
            if(currentRegular==key)currentRegular="two";
            tab.Busy=false;tab.Leased=false;tab.Pinned=false;
            tab.Unknown=false;tab.Indeterminate=false;
            await tab.View.CoreWebView2.ExecuteScriptAsync(
                "window.__neonaBusy=false");
            return RegularState(tab);
        }
        if(action=="regular-test-set-flags")
        {
            RegularTab tab=ExistingRegular(key);
            string flag=q.ContainsKey("flag")?Convert.ToString(q["flag"]):"";
            bool value=q.ContainsKey("value")&&Convert.ToBoolean(q["value"]);
            if(flag=="busy")tab.Busy=value;
            else if(flag=="leased")tab.Leased=value;
            else if(flag=="indeterminate")tab.Indeterminate=value;
            else if(flag=="unknown")tab.Unknown=value;
            else if(flag=="pinned")tab.Pinned=value;
            else throw new ArgumentException("Only test safety flags");
            return RegularState(tab);
        }
        if(action=="regular-test-page-busy")
        {
            RegularTab tab=ExistingRegular(key);
            if(tab.Sleeping || tab.View.CoreWebView2.IsSuspended ||
               currentRegular!=key || tab.Unknown || tab.Indeterminate)
                throw new UnauthorizedAccessException("Page activity only in active tab");
            bool busy=q.ContainsKey("busy")&&Convert.ToBoolean(q["busy"]);
            string result=await tab.View.CoreWebView2.ExecuteScriptAsync(
                "window.__neonaBusy="+(busy?"true":"false")+";window.__neonaBusy");
            return new Dictionary<string,object>{
                {"busy",result=="true"},{"state",RegularState(tab)}
            };
        }
        if(action=="regular-test-set-draft")
        {
            RegularTab tab=ExistingRegular(key);
            if(tab.Sleeping || tab.View.CoreWebView2.IsSuspended ||
               currentRegular!=key || tab.Unknown || tab.Indeterminate)
                throw new UnauthorizedAccessException("Draft edit only in active test tab");
            string draft=q.ContainsKey("draft")?Convert.ToString(q["draft"]):"";
            if(draft.Length>2000)
                throw new ArgumentException("Draft too long");
            string script="document.getElementById('draft').value="+
                json.Serialize(draft)+";"+
                "localStorage.setItem('neona_regular_saved', 'LOCAL-ONLY');"+
                "window.__neonaSessionToken";
            string result=await tab.View.CoreWebView2.ExecuteScriptAsync(script);
            return new Dictionary<string,object>{
                {"session_token",json.Deserialize<string>(result)},
                {"state",RegularState(tab)}
            };
        }
        if(action=="regular-test-read")
        {
            RegularTab tab=ExistingRegular(key);
            if(tab.Sleeping || tab.View.CoreWebView2.IsSuspended ||
               currentRegular!=key || tab.Unknown || tab.Indeterminate)
                throw new UnauthorizedAccessException("Cannot inspect sleeping/foreign tab");
            if(tab.View.CoreWebView2.Source!=tab.Url)
                throw new UnauthorizedAccessException("Fixture URL changed");
            string raw=await tab.View.CoreWebView2.ExecuteScriptAsync(
                "JSON.stringify({draft:document.getElementById('draft').value,"+
                "session:window.__neonaSessionToken,"+
                "ticks:window.__neonaTicks,"+
                "storage:localStorage.getItem('neona_regular_saved'),"+
                "busy:window.__neonaBusy,token:document.body.dataset.neonaSafe})");
            return new Dictionary<string,object>{
                {"page",json.Deserialize<string>(raw)},
                {"state",RegularState(tab)}
            };
        }
        throw new UnauthorizedAccessException("Unknown regular test operation");
    }

    // ─────────────── Synthetic ChatGPT page ONLY ───────────────

    private string ChatMockUrl(string slug)
    {
        if(!System.Text.RegularExpressions.Regex.IsMatch(
           slug ?? "",@"^synthetic-[A-Za-z0-9_-]{1,60}$"))
            throw new ArgumentException("Only local synthetic chat slugs");
        return new Uri(new Uri(baseUrl),
            "neona-chatgpt-test/c/"+slug).AbsoluteUri;
    }

    private bool AllowedChatMockUrl(string url)
    {
        try
        {
            Uri parsed=new Uri(url,UriKind.Absolute);
            Uri baseUri=new Uri(baseUrl);
            if(parsed.Scheme!="http" || parsed.Host!="127.0.0.1" ||
               parsed.Port!=baseUri.Port || parsed.Query!="" || parsed.Fragment!="")
                return false;
            string pathPrefix="/neona-chatgpt-test/c/";
            if(!parsed.AbsolutePath.StartsWith(pathPrefix,StringComparison.Ordinal))
                return false;
            string slug=parsed.AbsolutePath.Substring(pathPrefix.Length);
            return String.Equals(url,ChatMockUrl(slug),StringComparison.Ordinal);
        }
        catch{return false;}
    }

    private void ShowChatMock()
    {
        if(!chatInitialized)return;
        foreach(var pair in frames)
            pair.Value.Visibility=Visibility.Collapsed;
        chatFrame.Visibility=Visibility.Visible;
        foreach(var tab in regularTabs.Values)tab.Frame.Visibility=Visibility.Collapsed;
        currentRegular="";
        if(summary!=null)
            summary.Text="ChatGPT — только локальный макет, без реального сайта";
    }

    private async Task<bool> OpenMockChat(string slug)
    {
        if(!chatInitialized)throw new InvalidOperationException("No local chat view");
        string target=ChatMockUrl(slug);
        bool reused=String.Equals(chatMock.CoreWebView2.Source,target,
                                  StringComparison.Ordinal);
        if(!reused)
            await NavigateFirst(chatMock,target);
        chatSlug=slug;
        ShowChatMock();
        return reused;
    }

    private void OnMockChatMessage(CoreWebView2WebMessageReceivedEventArgs args)
    {
        if(stopping || !chatInitialized || !String.Equals(args.Source,
                         ChatMockUrl(chatSlug),StringComparison.Ordinal))
            return;
        Dictionary<string,object> payload;
        try
        {
            string raw=args.WebMessageAsJson;
            if(raw.Length>4096)return;
            payload=json.Deserialize<Dictionary<string,object>>(raw);
        }
        catch{return;}
        if(payload==null || !payload.ContainsKey("action") ||
           Convert.ToString(payload["action"])!="save-chat")
            return;
        string title=payload.ContainsKey("title")?
                     Convert.ToString(payload["title"]):"Локальный тест";
        if(String.IsNullOrWhiteSpace(title) || title.Length>180)
            return;
        // The URL is NOT supplied by the page: derive the accepted ChatPins
        // canonical *identifier* from the verified localhost route.
        // Never navigate any real chatgpt.com page.
        Emit(new Dictionary<string,object>{
            {"event","pins-ui"},{"action","save"},
            {"url","https://chatgpt.com/c/"+chatSlug},{"title",title}
        });
    }

    private async Task<object> HandlePinsRequest(
        string action,Dictionary<string,object> q)
    {
        if(action=="pins-panel")
        {
            bool visible=q.ContainsKey("visible") && Convert.ToBoolean(q["visible"]);
            if(pinsShown!=visible)TogglePins();
            return PinsSnapshot();
        }
        if(action=="pins-render")
        {
            Dictionary<string,object> state=q.ContainsKey("state")?
                q["state"] as Dictionary<string,object>:null;
            if(state==null)throw new ArgumentException("No valid ChatPins state");
            RenderPins(state);
            return PinsSnapshot();
        }
        if(action=="pins-feedback")
        {
            string message=q.ContainsKey("message")?Convert.ToString(q["message"]):"";
            pinsFeedback.Text=message.Length>160?message.Substring(0,160):message;
            return PinsSnapshot();
        }
        if(action=="pins-snapshot")
            return PinsSnapshot();
        if(action=="pins-show-mock")
        {
            ShowChatMock();
            return PinsSnapshot();
        }
        if(action=="pins-open")
        {
            string canonical=q.ContainsKey("url")?Convert.ToString(q["url"]):"";
            string prefix="https://chatgpt.com/c/";
            if(!canonical.StartsWith(prefix,StringComparison.Ordinal) ||
               canonical.IndexOfAny(new char[]{'?','#'})>=0)
                throw new ArgumentException("Not a synthetic ChatPins link");
            string slug=canonical.Substring(prefix.Length);
            bool reused=await OpenMockChat(slug);
            return new Dictionary<string,object>{
                {"reused",reused},{"tab_id","wv2-chatgpt-local-mock"},
                {"mock_url",chatMock.CoreWebView2.Source},
                {"navigation_count",chatNavigationCount}
            };
        }
        if(action=="pins-test-click-save")
        {
            if(!chatInitialized || !AllowedChatMockUrl(
                                  chatMock.CoreWebView2.Source))
                throw new InvalidOperationException("Local mock unavailable");
            await chatMock.CoreWebView2.ExecuteScriptAsync(
                "document.getElementById('neona-save-button').click()");
            return PinsSnapshot();
        }
        if(action=="pins-test-search")
        {
            string phrase=q.ContainsKey("query")?Convert.ToString(q["query"]):"";
            if(phrase.Length>180)throw new ArgumentException("Search too long");
            pinSearch.Text=phrase;
            return PinsSnapshot();
        }
        if(action=="pins-test-native-open")
        {
            string itemId=q.ContainsKey("item_id")?Convert.ToString(q["item_id"]):"";
            if(!pinsItems.ContainsKey(itemId))
                throw new ArgumentException("Unknown native pin");
            SelectNativePin(itemId);
            openPinButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return PinsSnapshot();
        }
        if(action=="pins-test-edit")
        {
            string itemId=q.ContainsKey("item_id")?Convert.ToString(q["item_id"]):"";
            if(!pinsItems.ContainsKey(itemId))
                throw new ArgumentException("Unknown native pin");
            SelectNativePin(itemId);
            editPinTitle.Text=q.ContainsKey("title")?Convert.ToString(q["title"]):"";
            editPinNote.Text=q.ContainsKey("note")?Convert.ToString(q["note"]):"";
            EmitPinsEdit(); // Same handler as the ACTUAL native WPF button.
            return PinsSnapshot();
        }
        throw new InvalidOperationException("Unknown native ChatPins operation");
    }

    private Dictionary<string,object> PinsSnapshot()
    {
        List<object> items=new List<object>();
        foreach(var pin in pinsItems)
        {
            items.Add(new Dictionary<string,object>{
                {"id",pin.Key},{"title",pin.Value.ContainsKey("title")?
                    Convert.ToString(pin.Value["title"]):""},
                {"note",pin.Value.ContainsKey("note")?
                    Convert.ToString(pin.Value["note"]):""}
            });
        }
        return new Dictionary<string,object>{
            {"panel_visible",pinsShown},
            {"item_count",pinsItems.Count},{"items",items},
            {"search_text",pinSearch==null?"":pinSearch.Text},
            {"visible_count",pinsList==null?0:pinsList.Items.Count},
            {"selected_id",selectedPin},{"revision",pinsRevision},
            {"communication_view_count",views.Count},
            {"chat_view_count",chatInitialized?1:0},
            {"chat_navigation_count",chatNavigationCount},
            {"chat_url",chatInitialized?chatMock.CoreWebView2.Source:""},
            {"mock_visible",chatFrame!=null && chatFrame.Visibility==Visibility.Visible},
            {"feedback",pinsFeedback==null?"":pinsFeedback.Text}
        };
    }

    private async Task NavigateFirst(WebView2 view,string expected)
    {
        TaskCompletionSource<bool> done=new TaskCompletionSource<bool>();
        EventHandler<CoreWebView2NavigationCompletedEventArgs> callback=null;
        callback=(sender,args)=>done.TrySetResult(args.IsSuccess);
        view.NavigationCompleted+=callback;
        try
        {
            view.CoreWebView2.Navigate(expected);
            if(await Task.WhenAny(done.Task,Task.Delay(20000))!=done.Task)
                throw new TimeoutException("Local WebView2 navigation timeout");
            if(!await done.Task)
                throw new InvalidOperationException("Failed to load local fixture");
        }
        finally { view.NavigationCompleted-=callback; }
    }

    private async Task Initialize()
    {
        try
        {
            string data=Path.Combine(root,"shared-user-data");
            Directory.CreateDirectory(data);
            CoreWebView2Environment env=
                await CoreWebView2Environment.CreateAsync(null,data,null);
            sharedEnvironment=env;
            foreach(string service in Services)
            foreach(string role in Roles)
            {
                if(stopping)return;
                string key=service+":"+role;
                WebView2 view=views[key];
                // Some WebView2 versions require visible view for first HWND.
                Select(key);
                var options=env.CreateCoreWebView2ControllerOptions();
                options.ProfileName=service+"-"+role;
                options.IsInPrivateModeEnabled=false;
                await view.EnsureCoreWebView2Async(env,options);
                if(stopping)return;
                if(view.CoreWebView2.Profile.ProfileName!=options.ProfileName)
                    throw new InvalidOperationException("Profile mismatch");
                if(mediaScripts61.ContainsKey(key))await mediaScripts61[key];
                await NavigateFirst(view,urls[key]);
                if(stopping)return;
                string marker=await LiveAuth(key);
                if(stopping)return;
                ShowStatus(key,marker);
            }
            // One additional TEMP-only mock ChatGPT view. The TEN
            // communication views and their profiles remain untouched.
            var chatOptions=env.CreateCoreWebView2ControllerOptions();
            chatOptions.ProfileName=chatProfile;
            chatOptions.IsInPrivateModeEnabled=false;
            foreach(var pair in frames)pair.Value.Visibility=Visibility.Collapsed;
            chatFrame.Visibility=Visibility.Visible;
            await chatMock.EnsureCoreWebView2Async(env,chatOptions);
            if(stopping)return;
            if(chatMock.CoreWebView2.Profile.ProfileName!=chatProfile)
                throw new InvalidOperationException("Mock profile is not isolated");
            await NavigateFirst(chatMock,ChatMockUrl(chatSlug));
            if(stopping)return;
            chatInitialized=true;
            Select("telegram:work");
            ready=true;
            StartMarkerChecks();
            Emit(new Dictionary<string,object>{
                {"event","ready"},{"generation",generation},{"slots",views.Count},
                {"shared_environment",true}
            });
            // Commands are test-only, received exclusively on stdin.
            // No listener socket, no raw script or content-extraction API.
            Thread reader=new Thread(new ThreadStart(CommandReader));
            reader.IsBackground=true;
            reader.Start();
        }
        catch(Exception ex)
        {
            Emit(new Dictionary<string,object>{
                {"event","startup-error"},
                {"code",ex.GetType().Name},
                {"detail",ex.Message}
            });
            RequestStop();
        }
    }

    private void StartMarkerChecks()
    {
        markerTimer=new DispatcherTimer();
        markerTimer.Interval=TimeSpan.FromSeconds(5);
        markerTimer.Tick+=async (sender,args)=>await RunUiWork(async ()=>{
            if(!ready || refreshing)return;
            refreshing=true;
            try
            {
                foreach(string service in Services)
                foreach(string role in Roles)
                {
                    if(stopping)break;
                    string key=service+":"+role;
                    string marker;
                    try{marker=await LiveAuth(key);}
                    catch{marker="unknown";}
                    if(stopping)return;
                    ShowStatus(key,marker);
                }
            }
            finally{refreshing=false;}
        });
        markerTimer.Start();
    }

    private void ShowStatus(string key,string state)
    {
        if(!indicators.ContainsKey(key))return;
        TextBlock output=indicators[key];
        if(state=="authorized_test")
        {
            output.Text="Тестовая сессия активна";
            output.Foreground=new SolidColorBrush(Color.FromRgb(123,216,157));
        }
        else if(state=="login_required")
        {
            output.Text="Вход отсутствует — требуется проверка";
            output.Foreground=new SolidColorBrush(Color.FromRgb(255,154,149));
        }
        else
        {
            output.Text="Статус входа неизвестен";
            output.Foreground=new SolidColorBrush(Color.FromRgb(237,188,115));
        }
    }

    private async Task<string> LiveAuth(string key)
    {
        if(!ready && views[key].CoreWebView2==null)
            return "unknown";
        if(!String.Equals(views[key].CoreWebView2.Source,urls[key],
                          StringComparison.Ordinal))
            return "unknown";
        string raw=await views[key].CoreWebView2.ExecuteScriptAsync(
            "document.body && document.body.getAttribute('data-neona-auth')");
        string marker=null;
        try{marker=json.Deserialize<string>(raw);}catch{marker=null;}
        if(marker=="authorized-test")return "authorized_test";
        if(marker=="login-required")return "login_required";
        return "unknown";
    }

    private void CommandReader()
    {
        string line;
        while(!stopping && (line=Console.In.ReadLine())!=null)
        {
            if(stopping)break;
            string raw=line;
            window.Dispatcher.BeginInvoke(
                new Action(async ()=>await RunUiWork(()=>HandleRequest(raw))));
        }
        if(!stopping)
            window.Dispatcher.BeginInvoke(new Action(RequestStop));
    }

    private Dictionary<string,object> State(string key,string auth)
    {
        WebView2 v=views[key];
        string current=v.CoreWebView2.Source ?? "";
        return new Dictionary<string,object>{
            {"key",key},{"tab_id",TabId(key)},{"generation",generation},
            {"profile",v.CoreWebView2.Profile.ProfileName},
            {"url",current},{"expected_url",urls[key]},
            {"auth",auth},{"navigation_count",navCounts[key]},
            {"view_count",views.Count}
        };
    }

    private async Task HandleRequest(string raw)
    {
        int id=0;
        try
        {
            if(raw.Length>262144)throw new InvalidOperationException("Request too long");
            Dictionary<string,object> q=json.Deserialize<Dictionary<string,object>>(raw);
            if(q==null || !q.ContainsKey("id") || !q.ContainsKey("cmd"))
                throw new ArgumentException("Malformed RPC envelope");
            id=Convert.ToInt32(q["id"]);
            string action=Convert.ToString(q["cmd"]);
            string key=q.ContainsKey("key") ? Convert.ToString(q["key"]) : "";
            if(!ready || stopping)throw new InvalidOperationException("Not ready");
            if(action=="shutdown")
            {
                Emit(new Dictionary<string,object>{
                    {"id",id},{"ok",true},{"result",new Dictionary<string,object>{{"stopping",true}}}
                });
                RequestStop();
                return;
            }
            // ChatPins UI state belongs to accepted Python SQLite; never
            // confuse its commands with protected messenger slot operations.
            if(action.StartsWith("pins-",StringComparison.Ordinal))
            {
                object pinsResult=await HandlePinsRequest(action,q);
                Emit(new Dictionary<string,object>{
                    {"id",id},{"ok",true},{"result",pinsResult}
                });
                return;
            }
            if(action.StartsWith("planner-",StringComparison.Ordinal))
            {
                object plannerResult=HandlePlannerRequest(action,q);
                Emit(new Dictionary<string,object>{
                    {"id",id},{"ok",true},{"result",plannerResult}
                });
                return;
            }
            if(action.StartsWith("regular-",StringComparison.Ordinal))
            {
                object regularResult=await HandleRegularRequest(action,q);
                Emit(new Dictionary<string,object>{
                    {"id",id},{"ok",true},{"result",regularResult}
                });
                return;
            }
            if(!views.ContainsKey(key))
                throw new ArgumentException("Slot key must be service:role");
            string auth=await LiveAuth(key);
            ShowStatus(key,auth);
            object result;
            if(action=="state" || action=="auth")
            {
                result=State(key,auth);
            }
            else if(action=="select")
            {
                if(!String.Equals(views[key].CoreWebView2.Source,urls[key],
                                  StringComparison.Ordinal))
                    throw new InvalidOperationException("Pinned tab URL changed");
                bool agent=q.ContainsKey("agent") && Convert.ToBoolean(q["agent"]);
                if(agent && auth!="authorized_test")
                    throw new UnauthorizedAccessException("Live login not confirmed");
                Select(key);
                result=new Dictionary<string,object>{
                    {"selected",true},{"key",key},{"tab_id",TabId(key)},
                    {"generation",generation},{"auth",auth},
                    {"navigation_count",navCounts[key]}
                };
            }
            else if(action=="test-seed")
            {
                if(!String.Equals(views[key].CoreWebView2.Source,urls[key],
                                  StringComparison.Ordinal))
                    throw new InvalidOperationException("Not the exact neutral slot");
                string tag=key.Replace(":","-");
                // Code is FIXED, values come only from the ten literal keys.
                await views[key].CoreWebView2.ExecuteScriptAsync(
                    "localStorage.setItem('neona_stage63_slot','"+tag+"');"+
                    "document.cookie='neona_stage63_cookie="+tag+
                    "; Max-Age=2592000; Path=/; SameSite=Lax';");
                result=new Dictionary<string,object>{{"seeded",true}};
            }
            else if(action=="test-inspect")
            {
                if(!String.Equals(views[key].CoreWebView2.Source,urls[key],
                                  StringComparison.Ordinal))
                    throw new InvalidOperationException("Not the exact neutral slot");
                string tag=key.Replace(":","-");
                string state=await views[key].CoreWebView2.ExecuteScriptAsync(
                    "localStorage.getItem('neona_stage63_slot')");
                string cookie=await views[key].CoreWebView2.ExecuteScriptAsync(
                    "document.cookie.includes('neona_stage63_cookie="+tag+"')");
                result=new Dictionary<string,object>{
                    {"storage_is_own",state==json.Serialize(tag)},
                    {"cookie_is_own",cookie=="true"},
                    {"own_tag",tag}
                };
            }
            else if(action=="test-set-auth")
            {
                if(!String.Equals(views[key].CoreWebView2.Source,urls[key],
                                  StringComparison.Ordinal))
                    throw new InvalidOperationException("Not exact neutral slot");
                string value=q.ContainsKey("marker")?Convert.ToString(q["marker"]):"";
                if(value!="authorized-test" && value!="login-required" && value!="unknown")
                    throw new ArgumentException("Not a test marker");
                await views[key].CoreWebView2.ExecuteScriptAsync(
                    "document.body.setAttribute('data-neona-auth','"+
                    value+"')");
                string checkedValue=await LiveAuth(key);
                ShowStatus(key,checkedValue);
                result=State(key,checkedValue);
            }
            else if(action=="test-login-redirect")
            {
                if(!String.Equals(views[key].CoreWebView2.Source,urls[key],
                                  StringComparison.Ordinal))
                    throw new InvalidOperationException("Redirect requires own fixture");
                await NavigateFirst(views[key],urls[key]+"/login");
                result=State(key,await LiveAuth(key));
            }
            else
                throw new InvalidOperationException("Method forbidden");
            Emit(new Dictionary<string,object>{{"id",id},{"ok",true},{"result",result}});
        }
        catch(Exception ex)
        {
            // Fixed error class only, no secrets, cookies or JS output.
            Emit(new Dictionary<string,object>{
                {"id",id},{"ok",false},{"error",ex.GetType().Name}
            });
        }
    }


    private static string WorkingStartUrl(string service)
    {
        switch(service)
        {
            case "max":return "https://web.max.ru/";
            case "telegram":return "https://web.telegram.org/k/";
            case "whatsapp":return "https://web.whatsapp.com/";
            case "vk":return "https://vk.ru/";
            case "instagram":return "https://www.instagram.com/";
            default:throw new ArgumentException("Unknown service");
        }
    }

    private static bool ServiceDomain(string host,string rootDomain)
    {
        return host==rootDomain || host.EndsWith("."+rootDomain,StringComparison.OrdinalIgnoreCase);
    }

    private static bool WorkingUrlAllowed(string key,string raw)
    {
        Uri u;
        if(!Uri.TryCreate(raw,UriKind.Absolute,out u)||u.Scheme!="https"||
           u.Port!=443||u.UserInfo.Length!=0)return false;
        string host=u.IdnHost.ToLowerInvariant();
        switch(key.Split(':')[0])
        {
           case "max":return host=="web.max.ru";
           case "telegram":return host=="web.telegram.org"&&(u.AbsolutePath=="/k"||u.AbsolutePath.StartsWith("/k/",StringComparison.Ordinal));
           case "whatsapp":return host=="web.whatsapp.com";
           // VK ID uses login.vk.com, persiq.vk.com and other first-party auth subdomains.
           case "vk":return ServiceDomain(host,"vk.ru")||ServiceDomain(host,"vk.com");
           // Instagram login may navigate through Meta's own account services.
           case "instagram":return ServiceDomain(host,"instagram.com")||
                ServiceDomain(host,"facebook.com")||ServiceDomain(host,"meta.com");
           default:return false;
        }
    }

    private static bool WorkingFrameAllowed(string raw)
    {
        if(raw=="about:blank"||raw=="about:srcdoc")return true;
        Uri u;
        if(!Uri.TryCreate(raw,UriKind.Absolute,out u))return false;
        // A WebView2 child iframe has its own origin isolation. The site may need
        // cross-origin HTTPS CAPTCHA/auth frames; don't apply top-level whitelist to it.
        if(u.Scheme=="https")return u.UserInfo.Length==0;
        return u.Scheme=="blob"||u.Scheme=="data";
    }

    private readonly Dictionary<string,Task<string>> mediaScripts61=new Dictionary<string,Task<string>>();
    // MAX opens document downloads through a new window on its dedicated file host.
    // Keep popups blocked; handle only the explicit, scoped PDF download, with no browser session secrets.
    private static bool MaxPdfAllowed689(string key,string origin,string target,bool authorized){
        Uri o,u;if(!authorized||(key!="max:work"&&key!="max:personal")||String.IsNullOrEmpty(target)||target.Length>16384||
           !Uri.TryCreate(origin,UriKind.Absolute,out o)||!Uri.TryCreate(target,UriKind.Absolute,out u))return false;
        return o.Scheme=="https"&&o.IsDefaultPort&&o.UserInfo.Length==0&&o.IdnHost=="web.max.ru"&&
            u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo.Length==0&&u.IdnHost=="fd.oneme.ru"&&u.Fragment.Length==0&&u.AbsolutePath!="/";
    }
    private static bool MaxPdfPayload689(byte[] b,string mime,long expected){
        string m=(mime??"").Split(';')[0].Trim().ToLowerInvariant();
        return b!=null&&b.Length>=100&&b.Length<=33554432&&(expected<0||b.LongLength==expected)&&
          (m=="application/pdf"||m=="application/octet-stream")&&Encoding.ASCII.GetString(b,0,5)=="%PDF-";
    }
    private readonly HashSet<string> maxPdfBusy690=new HashSet<string>();
    private async void MaxPdfNative690(CoreWebView2 opener,string key,string address,bool gesture){
        if(!working||readonlyConnector||paused57||(key!="max:work"&&key!="max:personal"))return;
        string tid="slot:"+key,source=opener.Source;
        var job=jobs5.FirstOrDefault(x=>x.tab==tid&&x.state=="waiting"&&x.until>DateTime.UtcNow);
        bool manual=gesture&&selected==key&&OwnerForeground();
        if(!MaxPdfAllowed689(key,source,address,job!=null||manual)||!maxPdfBusy690.Add(key))return;
        if(job==null){job=new Job5{id=Guid.NewGuid().ToString("N"),tab=tid,group=tid};jobs5.Add(job);}
        job.until=DateTime.UtcNow.AddSeconds(45);job.name="document.pdf";
        WebView2 view=null;string partial=null;bool claimed=false;
        var done=new TaskCompletionSource<bool>();const long cap=33554432L;
        Func<string,bool> same=u=>{Uri a,b;return Uri.TryCreate(address,UriKind.Absolute,out a)&&Uri.TryCreate(u,UriKind.Absolute,out b)&&a.AbsoluteUri==b.AbsoluteUri;};
        Func<bool> current=()=>!stopping&&!paused57&&opener.Source==source;
        Action<string> fail=reason=>{if(job.state!="completed"){job.state="failed";job.error=reason;done.TrySetResult(false);}};
        try{
            view=new WebView2{Width=1,Height=1,IsHitTestVisible=false,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
            display.Children.Add(view);
            var opts=sharedEnvironment.CreateCoreWebView2ControllerOptions();
            opts.ProfileName=key.Replace(':','-');opts.IsInPrivateModeEnabled=false;
            await view.EnsureCoreWebView2Async(sharedEnvironment,opts);
            var c=view.CoreWebView2;
            if(!current()||c.Profile.ProfileName!=opener.Profile.ProfileName||c.Profile.ProfileName!=opts.ProfileName)throw new IOException();
            c.Settings.AreHostObjectsAllowed=false;c.Settings.IsWebMessageEnabled=false;c.Settings.AreDevToolsEnabled=false;
            c.Settings.IsPasswordAutosaveEnabled=false;c.Settings.IsGeneralAutofillEnabled=false;c.Settings.IsScriptEnabled=false;
            c.NewWindowRequested+=(s,e)=>e.Handled=true;
            c.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
            c.FrameNavigationStarting+=(s,e)=>e.Cancel=true;
            c.NavigationStarting+=(s,e)=>{if(!same(e.Uri)||!current()){e.Cancel=true;fail("max_pdf_navigation_denied");}};
            c.DownloadStarting+=(s,e)=>{
                if(claimed||!current()||!same(e.DownloadOperation.Uri)){e.Cancel=true;return;}
                claimed=true;
                var total=e.DownloadOperation.TotalBytesToReceive;
                if(total>cap||!Path.GetExtension(e.ResultFilePath).Equals(".pdf",StringComparison.OrdinalIgnoreCase)){
                    e.Cancel=true;fail("max_pdf_type_or_size");return;
                }
                var op=e.DownloadOperation;
                if(!Transfer52(tid,e)||job.state!="running"){e.Cancel=true;fail("max_pdf_download_start");return;}
                op.BytesReceivedChanged+=(x,y)=>{if(op.BytesReceived>cap||!current()){try{op.Cancel();}catch{} }};
                op.StateChanged+=(x,y)=>{
                    if(op.State==CoreWebView2DownloadState.Completed){
                        if(job.state=="completed"&&job.bytes<=cap&&current())done.TrySetResult(true);
                        else {job.state="failed";job.error="max_pdf_unverified";done.TrySetResult(false);}
                    }else if(op.State==CoreWebView2DownloadState.Interrupted){fail("max_pdf_interrupted");}
                };
            };
            c.WebResourceResponseReceived+=async(s,e)=>{
                try{
                    if(claimed||!current()||!same(e.Request.Uri)||e.Request.Method!="GET")return;
                    var response=e.Response;
                    if(response.StatusCode!=200){claimed=true;fail("max_pdf_http_"+response.StatusCode);return;}
                    string type=response.Headers.Contains("Content-Type")?response.Headers.GetHeader("Content-Type"):"";
                    string mime=type.Split(';')[0].Trim().ToLowerInvariant();
                    if(mime!="application/pdf"&&mime!="application/octet-stream"){claimed=true;fail("max_pdf_type");return;}
                    if(response.Headers.Contains("Content-Disposition")&&response.Headers.GetHeader("Content-Disposition").TrimStart().StartsWith("attachment",StringComparison.OrdinalIgnoreCase))return;
                    claimed=true;job.state="running";
                    long expected=-1;if(response.Headers.Contains("Content-Length"))long.TryParse(response.Headers.GetHeader("Content-Length"),out expected);
                    if(expected>cap)throw new IOException();
                    using(var stream=await response.GetContentAsync())using(var ms=new MemoryStream()){
                        if(stream==null)throw new IOException();
                        byte[] buffer=new byte[65536];int n;
                        while((n=await stream.ReadAsync(buffer,0,buffer.Length))>0){if(!current()||ms.Length+n>cap||done.Task.IsCompleted)throw new IOException();ms.Write(buffer,0,n);}
                        byte[] bytes=ms.ToArray();
                        if(!current()||done.Task.IsCompleted||!MaxPdfPayload689(bytes,type,expected))throw new IOException();
                        var dir=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","Neona",key.Replace(":","-")));
                        for(var p=dir;p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
                        var path=Path.Combine(dir.FullName,"download-"+job.id+".pdf");
                        partial=path+".part";
                        using(var f=new FileStream(partial,FileMode.CreateNew,FileAccess.Write)){f.Write(bytes,0,bytes.Length);}
                        if(new FileInfo(partial).Length!=bytes.Length)throw new IOException();
                        File.Move(partial,path);partial=null;
                        job.path=path;job.bytes=bytes.Length;job.total=job.bytes;job.state="completed";job.error=null;done.TrySetResult(true);
                    }
                }catch{fail("max_pdf_response_unverified");}
            };
            c.Navigate(address);
            if(await Task.WhenAny(done.Task,Task.Delay(40000))!=done.Task){fail("max_pdf_timeout");try{if(job.transfer!=null)job.transfer.Cancel();}catch{}}
        }catch{fail("max_pdf_native_failed");}
        finally{
            maxPdfBusy690.Remove(key);
            if(view!=null){try{display.Children.Remove(view);view.Dispose();}catch{}}
            if(partial!=null)try{File.Delete(partial);}catch{}
        }
    }
    private void ConfigureWorkingView(WebView2 view,string key)
    {
        var core=view.CoreWebView2;
        core.DOMContentLoaded+=(o,e)=>{var picker686=InstallEmojiPicker20261223(core);};
        core.NavigationCompleted+=(o,e)=>{if(e.IsSuccess){var picker686=InstallEmojiPicker20261223(core);}};
        ApplyNativePasswords677(core,IsCredentialSlot677(key,core));
        core.Settings.IsWebMessageEnabled=false;
        core.Settings.AreHostObjectsAllowed=false;
        core.Settings.AreDevToolsEnabled=false;
        core.Settings.AreDefaultContextMenusEnabled=!readonlyConnector;
        core.ContextMenuRequested+=(o,e)=>SlotMenu61(core,key,e);
        if(!readonlyConnector)mediaScripts61[key]=core.AddScriptToExecuteOnDocumentCreatedAsync("(()=>{let hit=null,player=null;Object.defineProperty(window,'__neonaVideo62',{get:()=>player});Object.defineProperty(window,'__neonaPhotoHit',{get:()=>hit,configurable:false});\nconst stop=Event.prototype.stopImmediatePropagation;\nfor(const name of ['pointerdown','mousedown','pointerup','mouseup','contextmenu'])window.addEventListener(name,e=>{\nif(!e.isTrusted||name!=='contextmenu'&&e.button!==2)return;\nif(name==='contextmenu'){hit=null;player=null;}const target=e.composedPath()[0];if(target?.isContentEditable||target?.closest?.('input,textarea,[role=textbox]')){if(name==='contextmenu')stop.call(e);return;}const stack=document.elementsFromPoint(e.clientX,e.clientY);\nfor(const host of stack.slice()){if(!host.shadowRoot)continue;\nconst inner=host.shadowRoot.elementsFromPoint(e.clientX,e.clientY).filter(n=>n.getRootNode()===host.shadowRoot);\nstack.unshift(...inner);\nfor(const el of host.shadowRoot.querySelectorAll('video,img')){const r=el.getBoundingClientRect();if(r.left<=e.clientX&&r.right>=e.clientX&&r.top<=e.clientY&&r.bottom>=e.clientY&&r.width>50&&r.height>50&&getComputedStyle(el).visibility!=='hidden')stack.push(el)}}\nlet image='',video='',link='',bg='',v=null;\nfor(const el of stack){\nif(!link)link=el.closest('a[href]')?.href||'';\nif(!image&&el.tagName==='IMG'&&getComputedStyle(el).visibility==='visible'&&getComputedStyle(el).opacity!=='0'&&(el===target||el.closest('a,figure,picture,[role=img]')))image=el.currentSrc||el.src;\nif(el.tagName==='VIDEO'&&(!v||(!v.videoWidth&&el.videoWidth)||(v.paused&&!el.paused)))v=el;\nif(!bg){const m=getComputedStyle(el).backgroundImage.match(/^url\\([\"']?(.*?)[\"']?\\)$/);if(m)bg=m[1]}\n}\n\nif(name==='contextmenu')player=v;if(v)video=v.currentSrc||v.src||'stream';\nimage=image||v?.poster||'';\nif(true&&!image&&!video)return;\nstop.call(e);\nif(name==='contextmenu')hit={image,link,video,at:Date.now(),movie:(()=>{let n=stack.find(el=>el.closest('article,[data-post-id],.feed,.feed-w,.video_item,.wall_item'))?.closest('article,[data-post-id],.feed,.feed-w,.video_item,.wall_item');let a=[...new Set([...(n?.querySelectorAll('a[href]')||[])].map(x=>x.href).filter(x=>/[\\/=](?:video|clip)-?[0-9]+_[0-9]+|ok[.]ru\\/video\\/[0-9]+/.test(x)))];return a.length===1?a[0]:link})()};\n},true)})();");
        core.Settings.AreBrowserAcceleratorKeysEnabled=false;
        core.FrameNavigationStarting+=(sender,args)=>{
            Uri frameUrl;
            if(Uri.TryCreate(args.Uri,UriKind.Absolute,out frameUrl)&&frameUrl.Scheme=="https"){
                HashSet<string> hosts;
                if(!workingFrameHosts.TryGetValue(key,out hosts)){
                    hosts=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    workingFrameHosts[key]=hosts;
                }
                if(hosts.Count<25)hosts.Add(frameUrl.IdnHost.ToLowerInvariant());
            }
            if(!WorkingFrameAllowed(args.Uri)){
                args.Cancel=true;workingNavStatus[key]="blocked_unsafe_subframe";
            }
        };
        core.NewWindowRequested+=(sender,args)=>{
            Uri popup;
            if(Uri.TryCreate(args.Uri,UriKind.Absolute,out popup))
                workingPopupHost[key]=popup.IdnHost.ToLowerInvariant();
            // Do not open a different profile or external browser implicitly.
            args.Handled=true;
            MaxPdfNative690(core,key,args.Uri,args.IsUserInitiated);
        };
        core.NavigationCompleted+=(sender,args)=>{
            workingNavStatus[key]=args.IsSuccess?"loaded":("web_error_"+args.WebErrorStatus);
            if(selected==key)RefreshNavigationButtons();
        };
        core.PermissionRequested+=(sender,args)=>AskMic53(core,args,()=>selected==key);
        core.DownloadStarting+=(sender,args)=>{if(!Transfer52("slot:"+key,args))args.Cancel=true;};
    }

    // Микрофон только по решению владельца для текущего сайта
    // Разрешения хранятся для конкретного источника в текущем профиле.
    private string Permission58(CoreWebView2PermissionKind k){
        switch(k){
            case CoreWebView2PermissionKind.Camera:return "Камера";
            case CoreWebView2PermissionKind.Notifications:return "Уведомления";
            case CoreWebView2PermissionKind.ClipboardRead:return "Чтение буфера обмена";
            default:return "Микрофон";
        }
    }
    private async void ManageMic56(Button button,CoreWebView2PermissionKind requestKind=CoreWebView2PermissionKind.Microphone){
        bool dot=miraFrame64!=null&&miraFrame64.Visibility==Visibility.Visible;
          if(dot&&(requestKind!=CoreWebView2PermissionKind.Microphone||DotState36()!="opened")){
              MessageBox.Show(window,"Dot · "+DotState36()+"\nПроверьте dot-url.txt рядом с EXE, вход и адрес своего Dot. Доступно только разрешение микрофона.","Dot");return;}
          var tab=SelectedOrdinaryTab();
          Func<bool> current36=()=>dot ? (miraFrame64.Visibility==Visibility.Visible&&DotState36()=="opened") : ((miraFrame64==null||miraFrame64.Visibility!=Visibility.Visible)&&SelectedOrdinaryTab()==tab);
        var core=dot?mira64.CoreWebView2:tab==null||tab.View==null?null:tab.View.CoreWebView2;
        Uri uri;
        if(core==null||!Uri.TryCreate(core.Source,UriKind.Absolute,out uri)||uri.Scheme!="https"){
            MessageBox.Show(window,"Сначала откройте сайт HTTPS.","Микрофон");return;
        }
        var origin=uri.GetLeftPart(UriPartial.Authority);
        button.IsEnabled=false;
        try{
            var profile=core.Profile;
            var kind=requestKind;
            var states=await profile.GetNonDefaultPermissionSettingsAsync();
            var setting=states.FirstOrDefault(x=>x.PermissionKind==kind&&x.PermissionOrigin.TrimEnd('/')==origin);
            var state=setting==null?CoreWebView2PermissionState.Default:setting.PermissionState;
            if(!current36()||new Uri(core.Source).GetLeftPart(UriPartial.Authority)!=origin)return;
            var answer=MessageBox.Show(window,(dot?"Dot · ":"")+origin+"\nДоступ в этом профиле: "+(state==CoreWebView2PermissionState.Allow?"разрешён":state==CoreWebView2PermissionState.Deny?"запрещён":"по запросу")+"\n\nДа — разрешить доступ для сайта в этой группе.\nНет — запретить.\nОтмена — оставить как есть.",Permission58(requestKind),MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Cancel);
            if(answer==MessageBoxResult.Cancel||!current36()||new Uri(core.Source).GetLeftPart(UriPartial.Authority)!=origin)return;
            var next=answer==MessageBoxResult.Yes?CoreWebView2PermissionState.Allow:CoreWebView2PermissionState.Deny;
            await profile.SetPermissionStateAsync(kind,origin,next);
            var verify=await profile.GetNonDefaultPermissionSettingsAsync();
            if(!verify.Any(x=>x.PermissionKind==kind&&x.PermissionOrigin.TrimEnd('/')==origin&&x.PermissionState==next))throw new InvalidOperationException("Профиль не подтвердил разрешение.");
            if(!current36()||new Uri(core.Source).GetLeftPart(UriPartial.Authority)!=origin)return;
            if(MessageBox.Show(window,Permission58(requestKind)+" · "+(next==CoreWebView2PermissionState.Allow?"разрешён":"запрещён")+" для "+origin+". Обновить страницу сейчас? Несохранённый текст может исчезнуть.",Permission58(requestKind),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes&&current36()&&new Uri(core.Source).GetLeftPart(UriPartial.Authority)==origin)core.Reload();
        }catch(Exception ex){MessageBox.Show(window,"Не удалось подтвердить доступ: "+ex.Message,Permission58(requestKind));}
        finally{button.IsEnabled=true;}
    }
    private async void AskMic53(CoreWebView2 core,CoreWebView2PermissionRequestedEventArgs e,Func<bool> current){
        if(e.PermissionKind!=CoreWebView2PermissionKind.Microphone&&e.PermissionKind!=CoreWebView2PermissionKind.Camera&&e.PermissionKind!=CoreWebView2PermissionKind.Notifications&&e.PermissionKind!=CoreWebView2PermissionKind.ClipboardRead){e.State=CoreWebView2PermissionState.Deny;return;}
        var hold=e.GetDeferral();
        try{
            e.SavesInProfile=false;
            e.State=CoreWebView2PermissionState.Deny;
            await Task.Yield();
            Uri u;
            if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)||u.Scheme!="https"||!current())return;
            string origin=u.GetLeftPart(UriPartial.Authority);
            if(new Uri(core.Source).GetLeftPart(UriPartial.Authority)!=origin)return;
            var states=await core.Profile.GetNonDefaultPermissionSettingsAsync();
            var setting=states.FirstOrDefault(x=>x.PermissionKind==e.PermissionKind&&x.PermissionOrigin.TrimEnd('/')==origin);
            if(!current()||new Uri(core.Source).GetLeftPart(UriPartial.Authority)!=origin)return;
            if(setting!=null){e.State=setting.PermissionState;return;}
            if(e.PermissionKind==CoreWebView2PermissionKind.Microphone&&window.IsActive&&MessageBox.Show(window,"Разрешить сайту "+origin+" использовать микрофон для этой записи?","Neona · Микрофон",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes&&current()&&new Uri(core.Source).GetLeftPart(UriPartial.Authority)==origin)e.State=CoreWebView2PermissionState.Allow;
        }catch{}finally{hold.Complete();}
    }
    private async Task InitializeWorking()
    {
        try
        {
            string data=Path.Combine(root,"profiles");
            if(Directory.Exists(data)&&(File.GetAttributes(data)&FileAttributes.ReparsePoint)!=0)
                throw new InvalidOperationException();
            var options=new CoreWebView2EnvironmentOptions("--disable-background-networking --no-first-run --no-default-browser-check");
            TracePhase("environment_create_begin");
            var env=await CoreWebView2Environment.CreateAsync(null,data,options);
            TracePhase("environment_create_end");
            if(stopping)return;
            if(!String.Equals(Path.GetFullPath(data),Path.GetFullPath(env.UserDataFolder),StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException();
            sharedEnvironment=env;
            ready=true;
            if(readonlyConnector){await PrepareReadonlyConnector();return;}
            StartAgentRoute();StartAgentBridge();
            if(!agentParallelTest){
                if(!workspaceTabsReady)throw new InvalidOperationException();
                var restore=agentWorkspaces.Values.FirstOrDefault(w=>w.Id==lastOwnerGroup&&w.SelectedId!=null&&!w.Closed)
                    ??agentWorkspaces.Values.FirstOrDefault(w=>w.SelectedId!=null&&!w.Closed);
                FocusWorkspace(agentWorkspaces[OwnerWorkspace]);
                // The visible browser always opens outside a group.
                await StartLocalVerification();if(!ownerAcceptance&&miraLabel64!=null)await Init64(true);
                if(ownerAcceptance)Emit(new Dictionary<string,object>{{"event","owner_ready"}});
            }
        }
        catch
        {
            if(!stopping)summary.Text="Не удалось открыть отдельные профили. Рабочие браузеры не изменены.";
        }
    }

    // Explicit owner action only. Never called by selection or tab activation.
    private void ReloadWorkingSlot(string key)
    {
        if(!working||stopping||readonlyConnector||!views.ContainsKey(key))return;
        var view=views[key];
        if(view==null||view.CoreWebView2==null){
            if(indicators.ContainsKey(key))
                indicators[key].Text="Сначала откройте аккаунт";
            return;
        }
        var core=view.CoreWebView2;
        try{
            if(core.Source=="about:blank"||!WorkingUrlAllowed(key,core.Source))
                core.Navigate(urls[key]);
            else
                core.Reload();
            indicators[key].Text="Обновляю по запросу…";
        }
        catch{
            indicators[key].Text="Не удалось обновить страницу";
        }
    }

    private async Task OpenWorking(string key)
    {
        if(stopping||agentParallelTest||ownerAcceptance||!views.ContainsKey(key))return;
        Select(key);
        if(sharedEnvironment==null){summary.Text="Идёт подготовка профилей.";return;}
        var view=views[key];
        var indicator=indicators[key];
        // Switching NEVER navigates or reloads an already initialized slot.
        // This is critical for WhatsApp, which re-downloads messages on every reload.
        if(workingStarted.Contains(key)){
            if(view.CoreWebView2!=null){
                RefreshNavigationButtons();
                return;
            }
            // Initialization failed without creating a view: allow only
            // the first initialization retry, not a reload of any live view.
            workingStarted.Remove(key);
        }
        if(!workingStarted.Add(key))return;
        indicator.Text="Открывается";
        try
        {
            var options=sharedEnvironment.CreateCoreWebView2ControllerOptions();
            options.ProfileName=key.Replace(':','-');
            options.IsInPrivateModeEnabled=false;
            await view.EnsureCoreWebView2Async(sharedEnvironment,options);
            if(stopping)return;
            if(view.CoreWebView2.Profile.ProfileName!=options.ProfileName)throw new InvalidOperationException();
            view.CoreWebView2.NavigationCompleted+=(sender,e)=>{
                if(!stopping){
                    indicator.Text=e.IsSuccess?"Открыт · вход вручную":"Не загрузился · нажмите ⟳ Обновить";
                    if(selected==key)RefreshNavigationButtons();
                }
            };
            if(mediaScripts61.ContainsKey(key))await mediaScripts61[key];
            view.CoreWebView2.Navigate(urls[key]);
        }
        catch
        {
            if(view.CoreWebView2==null)workingStarted.Remove(key);
            if(!stopping)indicator.Text="Не удалось открыть · нажмите ещё раз";
        }
    }



    private static bool AgentPublicAllowed(string value)
    {
        Uri u;
        if(!Uri.TryCreate(value,UriKind.Absolute,out u)||u.Scheme!="https"||u.Port!=443||
           u.UserInfo.Length!=0||u.AbsolutePath!="/"||u.Query!=""||u.Fragment!="")return false;
        return Array.IndexOf(PublicAgentSites,u.AbsoluteUri)>=0;
    }

    private static string PublicTabKey(string url)
    {
        return "ordinary:"+new Uri(url).Host;
    }

    private bool AgentRouteAllowed(string value)
    {
        if(!agentParallelTest)return AgentPublicAllowed(value);
        return Enumerable.Range(1,4).Any(i=>String.Equals(value,baseUrl+"parallel-fixture/"+i,StringComparison.Ordinal));
    }

    private string AgentResource(string url)
    {
        return agentParallelTest?"fixture-"+new Uri(url).Segments.Last():new Uri(url).Host;
    }

    private string AgentTabKey(string url,string workspace)
    {
        return workspace+"|public|"+AgentResource(url);
    }

    private string AgentProfile(string url,string workspace)
    {
        // Retain the owner's former public profile names. Chat profiles are separate.
        return "neona-agent-public-"+(workspace==OwnerWorkspace?"":workspace+"-")+AgentResource(url).Replace('.','-');
    }

    private void RefreshWorkspacePicker()
    {
        if(workspaceGroupsList==null)return;
        RenderWorkspaceGroups();
        RenderWorkspaceTabs();
        RefreshOwnerHandoff();
        RefreshNavigationButtons();
    }

    private Button GroupButton(string caption,string automationId)
    {
        var b=new NeonaButton617{Content=caption,Padding=new Thickness(6,4,6,4),Margin=new Thickness(0,2,0,2),HorizontalContentAlignment=HorizontalAlignment.Left};
        System.Windows.Automation.AutomationProperties.SetAutomationId(b,automationId);
        return b;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hwnd,int index);
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd,int index,IntPtr value);
    private IntPtr BackgroundWindowMessage(IntPtr hwnd,int message,IntPtr wparam,IntPtr lparam,ref bool handled)
    {
        if(message==0x0021){handled=true;return new IntPtr(3);} // WM_MOUSEACTIVATE: MA_NOACTIVATE
        return IntPtr.Zero;
    }
    private void RenderWorkspaceGroups()
    {
        // Replace the rows, not the Expander: only a user click changes expansion.
        string draft=workspaceNameEditor!=null?workspaceNameEditor.Text:null;
        workspaceNameEditor=null;
        ClearDragHighlight();workspaceGroupsList.Children.Clear();dropRows.Clear();groupDropSurfaces.Clear();groupTabRows.Clear();
        foreach(var w in agentWorkspaces.Values.OrderBy(x=>x.Id==OwnerWorkspace?0:1).ThenBy(x=>x.Label).ThenBy(x=>x.Id)){
            var id=w.Id;
            var row=new DockPanel{LastChildFill=true,Background=Brushes.Transparent};
            dropRows[id]=row;
            var tabs=publicAgentTabs.Values.Where(t=>t.Workspace==id).ToArray();
            bool expanded; if(!groupExpansion.TryGetValue(id,out expanded)){expanded=true;groupExpansion[id]=true;}
            var arrow=GroupButton(expanded?"▾":"▸","NeonaGroupToggle-"+id);
            arrow.Width=25;arrow.ToolTip=expanded?"Свернуть вкладки":"Раскрыть вкладки";
            System.Windows.Automation.AutomationProperties.SetName(arrow,(expanded?"Свернуть ":"Раскрыть ")+w.Label);
            arrow.Click+=(o,e)=>{if(!OwnerUiAllowed())return;groupExpansion[id]=!groupExpansion[id];RenderWorkspaceGroups();};
            DockPanel.SetDock(arrow,Dock.Left);row.Children.Add(arrow);
            if(id!=OwnerWorkspace){
                var pencil=GroupButton("\u270e","NeonaGroupRename-"+id);
                pencil.Width=32;
                pencil.ToolTip="Редактировать название группы";
                pencil.HorizontalContentAlignment=HorizontalAlignment.Center;
                pencil.Foreground=White;pencil.Background=Surface;
                pencil.IsEnabled=workspaceLabelsReady;
                pencil.Click+=(o,e)=>BeginRename(id);
                DockPanel.SetDock(pencil,Dock.Right);row.Children.Add(pencil);
            }
            if(id!=OwnerWorkspace){
                var deleteGroup=GroupButton("\u00d7","NeonaDeleteGroup-"+id);
                deleteGroup.Width=28;
                deleteGroup.ToolTip="Удалить группу и закрыть все её вкладки";
                deleteGroup.HorizontalContentAlignment=HorizontalAlignment.Center;
                deleteGroup.Foreground=White;deleteGroup.Background=Surface;
                deleteGroup.Click+=(o,e)=>DeleteOwnerGroup(w);
                DockPanel.SetDock(deleteGroup,Dock.Right);row.Children.Add(deleteGroup);
            }
            if(editingWorkspace==id){
                var controls=new DockPanel{LastChildFill=true};
                var cancel=GroupButton("×","NeonaRenameCancel-"+id);
                var save=GroupButton("✓","NeonaRenameSave-"+id);
                cancel.ToolTip="Отмена (Esc)";save.ToolTip="Сохранить (Enter)";
                cancel.Click+=(o,e)=>CancelRename();
                save.Click+=(o,e)=>RenameSelectedWorkspace();
                DockPanel.SetDock(cancel,Dock.Right);controls.Children.Add(cancel);
                DockPanel.SetDock(save,Dock.Right);controls.Children.Add(save);
                workspaceNameEditor=new TextBox{Text=draft??w.Label,MaxLength=100,Padding=new Thickness(4),Margin=new Thickness(0,2,0,2)};
                System.Windows.Automation.AutomationProperties.SetAutomationId(workspaceNameEditor,"NeonaGroupEdit-"+id);
                workspaceNameEditor.KeyDown+=(o,e)=>{
                    if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;RenameSelectedWorkspace();}
                    else if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;CancelRename();}
                };
                controls.Children.Add(workspaceNameEditor);row.Children.Add(controls);
            }else{
                var caption=id==OwnerWorkspace?"\u0411\u0440\u0430\u0443\u0437\u0435\u0440 \u00b7 \u0431\u0435\u0437 \u0433\u0440\u0443\u043f\u043f\u044b":w.Label;
                var select=GroupButton((activeWorkspace==id?"\u25cf  ":"")+caption+" ("+tabs.Length+")","NeonaGroup-"+id);
                var group694=new StackPanel();group694.Children.Add(Badge694(id,true));group694.Children.Add(new TextBlock{Text=select.Content.ToString(),TextTrimming=TextTrimming.CharacterEllipsis});select.Content=group694;
                select.Foreground=White;select.BorderBrush=activeWorkspace==id?Brushes.White:Brushes.Transparent;select.Background=activeWorkspace==id?new SolidColorBrush(Color.FromRgb(45,99,150)):Surface;
                select.Click+=(o,e)=>{if(!OwnerUiAllowed())return;groupExpansion[id]=true;HideMoveTargets();FocusWorkspace(w);};
                row.Children.Add(select);
            }
            workspaceGroupsList.Children.Add(row);
            var children=new StackPanel{Margin=new Thickness(19,0,0,4),Background=Brushes.Transparent,Visibility=expanded?Visibility.Visible:Visibility.Collapsed};
            groupDropSurfaces[id]=children;
            System.Windows.Automation.AutomationProperties.SetAutomationId(children,"NeonaGroupTabs-"+id);
            foreach(var tab in tabs){
                var tabLine=new Grid{Margin=new Thickness(0,0,0,0),Background=Brushes.Transparent};
                tabLine.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
                tabLine.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
                var button=CreateOwnerTabButton(tab,true);
                button.HorizontalAlignment=HorizontalAlignment.Stretch;
                Grid.SetColumn(button,0);
                tabLine.Children.Add(button);
                var closeTab=GroupButton("\u00d7","NeonaGroupTabClose-"+tab.Id);
                closeTab.Width=29;
                closeTab.Padding=new Thickness(4,4,4,4);
                closeTab.HorizontalContentAlignment=HorizontalAlignment.Center;
                closeTab.VerticalAlignment=VerticalAlignment.Center;
                closeTab.ToolTip="\u0417\u0430\u043a\u0440\u044b\u0442\u044c \u0432\u043a\u043b\u0430\u0434\u043a\u0443";
                closeTab.Foreground=White;
                closeTab.Background=Surface;
                closeTab.Focusable=false;
                closeTab.IsEnabled=tab.Manual&&tab.OwnerPersistent&&!readonlyConnector;
                closeTab.Click+=(o,e)=>{CancelOwnerDrag(null);CloseOwnerTabFromList(tab);};
                Grid.SetColumn(closeTab,1);
                tabLine.Children.Add(closeTab);

                children.Children.Add(tabLine);
                groupTabRows[tab.Id]=button;
            }
            if(tabs.Length==0)children.Children.Add(Text("Нет вкладок",10,Muted));
            workspaceGroupsList.Children.Add(children);
        }
    }

    private void BeginRename(string id)
    {
        if(!OwnerUiAllowed()||!workspaceLabelsReady||!agentWorkspaces.ContainsKey(id))return;
        editingWorkspace=id;menuWorkspace=null;workspaceNameEditor=null;
        RenderWorkspaceGroups();
        if(workspaceNameEditor!=null){
            workspaceNameEditor.Focus();
            workspaceNameEditor.SelectAll();
        }
    }
    private void CancelRename()
    {
        if(!OwnerUiAllowed())return;
        editingWorkspace=null;menuWorkspace=null;workspaceNameEditor=null;
        RenderWorkspaceGroups();workspaceNameStatus.Text="";
    }
    private static bool ValidWorkspaceLabel(string name)
    {
        return !String.IsNullOrWhiteSpace(name)&&name.Length<=100&&!name.Any(Char.IsControl);
    }
    private void LoadWorkspaceLabels()
    {
        workspaceLabelsReady=false;
        if(File.Exists(workspaceLabelPath)){
            var f=new FileInfo(workspaceLabelPath);
            if((f.Attributes&FileAttributes.ReparsePoint)!=0||f.Length>65536)throw new InvalidOperationException();
            var labels=json.Deserialize<Dictionary<string,string>>(File.ReadAllText(workspaceLabelPath));
            if(labels==null||labels.Count>65||labels.Any(x=>!ValidWorkspaceLabel(x.Value)))throw new InvalidOperationException();
            foreach(var pair in labels){
                AgentWorkspace w;
                if(agentWorkspaces.TryGetValue(pair.Key,out w))w.Label=pair.Value;
                // Local display groups, NEVER a caller registration or capability.
                else if(ValidAgentId(pair.Key)&&agentWorkspaces.Count<65)
                    agentWorkspaces.Add(pair.Key,new AgentWorkspace{Id=pair.Key,Label=pair.Value});
            }
        }

        workspaceLabelsReady=true;
        if(working&&!readonlyConnector&&!agentParallelTest){
            AgentWorkspace browser;
            if(agentWorkspaces.TryGetValue(OwnerWorkspace,out browser)&&browser.Label!="Браузер · без группы"){
                if(agentWorkspaces.Count>=65)throw new InvalidOperationException();
                string formerName=browser.Label,legacyId=Guid.NewGuid().ToString("N");
                var recovered=new AgentWorkspace{Id=legacyId,Label=formerName};
                agentWorkspaces.Add(legacyId,recovered);
                browser.Label="Браузер · без группы";
                try{PersistWorkspaceLabels();}
                catch{
                    agentWorkspaces.Remove(legacyId);browser.Label=formerName;
                    throw;
                }
            }
        }
    }
    private void PersistWorkspaceLabels()
    {
        if(!workspaceLabelsReady)throw new InvalidOperationException();
        for(var p=new DirectoryInfo(Path.GetDirectoryName(workspaceLabelPath));p!=null;p=p.Parent)
            if((p.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException();
        if(File.Exists(workspaceLabelPath)&&(File.GetAttributes(workspaceLabelPath)&FileAttributes.ReparsePoint)!=0)
            throw new InvalidOperationException();
        string tmp=workspaceLabelPath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(f,new System.Text.UTF8Encoding(false))){
                writer.Write(json.Serialize(agentWorkspaces.Values.ToDictionary(x=>x.Id,x=>x.Label)));writer.Flush();f.Flush(true);
            }
            if(File.Exists(workspaceLabelPath))File.Replace(tmp,workspaceLabelPath,null);
            else File.Move(tmp,workspaceLabelPath);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    private void CreateOwnerGroup()
    {
        if(!OwnerUiAllowed()){OwnerDiagnostic("group_owner_not_foreground");return;}
        var created=CreateOwnerGroupCore();
        if(created!=null)BeginRename(created.Id);
    }

    // Close all tabs only after explicit owner confirmation.
    // The permanent ungrouped browser tray cannot be deleted.
    private void DeleteOwnerGroup(AgentWorkspace group)
    {
        if(!OwnerUiAllowed()||!workspaceLabelsReady||group==null||
           group.Id==OwnerWorkspace||!agentWorkspaces.ContainsKey(group.Id)||group.Busy){
            OwnerDiagnostic("group_create_unavailable");return;
        }
        var tabs=publicAgentTabs.Values.Where(t=>t.Workspace==group.Id).ToArray();
        if(tabs.Any(t=>t.PopupPending||t.State=="loading"||agentRunning.Contains(t.Key)||
                      agentQuarantined.Contains(t.Key)||
                      (agentQueues.ContainsKey(t.Key)&&agentQueues[t.Key].Count!=0))){
            if(ownerAddressStatus!=null)ownerAddressStatus.Text="Закрытие группы недоступно, пока вкладки заняты.";
            return;
        }
        string message="Удалить группу «"+group.Label+"»?\nВсе её вкладки будут закрыты ("+tabs.Length+"). Сохранённые входы в сайты останутся.";
        if(MessageBox.Show(window,message,"Удаление группы",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)
            return;
        if(!OwnerUiAllowed()||!agentWorkspaces.ContainsKey(group.Id))return;
        CancelOwnerDrag(null);
        string previousActive=activeWorkspace,previousLast=lastOwnerGroup;
        if(activeWorkspace==group.Id)activeWorkspace=OwnerWorkspace;
        if(lastOwnerGroup==group.Id)lastOwnerGroup=OwnerWorkspace;
        foreach(var tab in tabs)publicAgentTabs.Remove(tab.Key);
        agentWorkspaces.Remove(group.Id);
        try{
            // Manifest first: an interrupted update leaves at worst an empty group.
            SaveOwnerTabs();
            PersistWorkspaceLabels();
        }catch{
            agentWorkspaces.Add(group.Id,group);
            foreach(var tab in tabs)publicAgentTabs.Add(tab.Key,tab);
            activeWorkspace=previousActive;lastOwnerGroup=previousLast;
            try{SaveOwnerTabs();PersistWorkspaceLabels();}catch{}
            OwnerDiagnostic("group_save_failed");
            return;
        }
        editingWorkspace=null;menuWorkspace=null;workspaceNameEditor=null;
        groupExpansion.Remove(group.Id);
        foreach(var tab in tabs){
            RevokeManual(tab);
            foreach(var key in crossGrants.Where(p=>p.Value.Tab==tab.Id).Select(p=>p.Key).ToArray())crossGrants.Remove(key);
            foreach(var key in agentSelections.Where(p=>p.Value==tab.Id).Select(p=>p.Key).ToArray())agentSelections.Remove(key);
            agentQueues.Remove(tab.Key);
            try{if(tab.View!=null)tab.View.Dispose();}catch{}
            display.Children.Remove(tab.Frame);
        }
        if(previousActive==group.Id)FocusWorkspace(agentWorkspaces[OwnerWorkspace]);
        else RefreshWorkspacePicker();
        if(ownerAddressStatus!=null)ownerAddressStatus.Text="Группа удалена.";
    }

    private AgentWorkspace CreateOwnerGroupCore()
    {
        if(stopping||!workspaceLabelsReady||agentWorkspaces.Count>=65){OwnerDiagnostic("group_create_unavailable");return null;}
        var id=Guid.NewGuid().ToString("N");
        var w=new AgentWorkspace{Id=id,Label="Новая группа"};
        agentWorkspaces.Add(id,w);
        try{PersistWorkspaceLabels();}
        catch{agentWorkspaces.Remove(id);OwnerDiagnostic("group_save_failed");return null;}
        RefreshWorkspacePicker();OwnerDiagnostic("group_created");return w;
    }
    private void RenameSelectedWorkspace()
    {
        if(!OwnerUiAllowed()||!workspaceLabelsReady||editingWorkspace==null||workspaceNameEditor==null)return;
        AgentWorkspace w;if(!agentWorkspaces.TryGetValue(editingWorkspace,out w))return;
        string label=workspaceNameEditor.Text.Trim(),prior=w.Label;
        if(!ValidWorkspaceLabel(label)){workspaceNameStatus.Text="Введите название (1–100 символов).";return;}
        w.Label=label;
        try{PersistWorkspaceLabels();}
        catch{w.Label=prior;workspaceNameStatus.Text="Не удалось сохранить название.";return;}
        lastRenameMs=AgentClock();
        editingWorkspace=null;menuWorkspace=null;workspaceNameEditor=null;
        if(activeWorkspace==w.Id){
            var tab=SelectedOrdinaryTab();
            summary.Text="Рабочая группа · "+label+(tab==null?(w.Closed?" · закрыта":" · нет вкладок"):" · "+new Uri(tab.Url).Host);
        }
        RefreshWorkspacePicker();workspaceNameStatus.Text="";
    }

    // Persist only approved root URLs and workspace membership, plus UI selection.
    // No browser state, history, page content, cookies, tokens, or old tab IDs.
    private void SaveWorkspaceTabs()
    {
        if(!agentParallelTest){SaveOwnerTabs();return;}
        if(!workspaceTabsReady)throw new InvalidOperationException("Workspace storage unavailable");
        for(var p=new DirectoryInfo(Path.GetDirectoryName(workspaceTabsPath));p!=null;p=p.Parent)
            if((p.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException();
        if(File.Exists(workspaceTabsPath)&&(File.GetAttributes(workspaceTabsPath)&FileAttributes.ReparsePoint)!=0)
            throw new InvalidOperationException();
        var rows=agentWorkspaces.Values.Select(w=>{
            var own=publicAgentTabs.Values.Where(t=>t.Workspace==w.Id&&!t.Manual).ToArray();
            string selectedUrl=w.Closed?w.RestoreSelectionUrl:own.Where(t=>t.Id==w.SelectedId).Select(t=>t.Url).FirstOrDefault();
            return new Dictionary<string,object>{
                {"workspace",w.Id},{"closed",w.Closed},
                {"urls",(w.Closed?w.SavedUrls:own.Select(t=>t.Url).ToList()).Where(AgentRouteAllowed).Distinct().ToArray()},
                {"selected",AgentRouteAllowed(selectedUrl)?selectedUrl:null}
            };
        }).ToArray();
        string tmp=workspaceTabsPath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(f,new System.Text.UTF8Encoding(false))){
                writer.Write(json.Serialize(rows));writer.Flush();f.Flush(true);
            }
            if(File.Exists(workspaceTabsPath))File.Replace(tmp,workspaceTabsPath,null);
            else File.Move(tmp,workspaceTabsPath);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }

    static string Chat694(string stored,string current){
        Uri prior,u;Guid chat;
        if(!Uri.TryCreate(stored,UriKind.Absolute,out prior)||prior.GetLeftPart(UriPartial.Authority)!="https://chatgpt.com"||
           !Uri.TryCreate(current,UriKind.Absolute,out u)||u.GetLeftPart(UriPartial.Authority)!="https://chatgpt.com"||
           u.UserInfo!=""||!u.AbsolutePath.StartsWith("/c/",StringComparison.Ordinal)||u.AbsolutePath.Length!=39||
           !Guid.TryParseExact(u.AbsolutePath.Substring(3),"D",out chat))return stored;
        return u.GetLeftPart(UriPartial.Path);
    }
    string Stored694(PublicAgentTab t){
        try{if(t.State=="loaded"&&!t.ErrorPage619&&t.View!=null&&t.View.CoreWebView2!=null)
            return Chat694(t.Url,t.View.CoreWebView2.Source);}catch{}
        return t.Url;
    }
    void SaveChat694(PublicAgentTab t,CoreWebView2 core){
        try{
            if(stopping||!workspaceTabsReady||agentParallelTest||!t.OwnerPersistent||t.PopupPending||
               !OwnerTabStillPresent(t)||t.View==null||t.View.CoreWebView2!=core||t.State!="loaded"||t.ErrorPage619)return;
            var url=Chat694(t.Url,core.Source);
            if(url!=t.Url||url.StartsWith("https://chatgpt.com/c/",StringComparison.Ordinal))SaveWorkspaceTabs();
        }catch{OwnerDiagnostic("chat_save_failed");}
    }
    // Origin is public in the owner manifest. Path is protected per tab by DPAPI.
    private void SaveOwnerTabs()
    {
        if(!workspaceTabsReady||String.IsNullOrEmpty(ownerManifestPath))throw new InvalidOperationException();
        for(var p=new DirectoryInfo(Path.GetDirectoryName(ownerManifestPath));p!=null;p=p.Parent)
            if((p.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException();
        if(File.Exists(ownerManifestPath)&&(File.GetAttributes(ownerManifestPath)&FileAttributes.ReparsePoint)!=0)
            throw new InvalidOperationException();
        var rows=agentWorkspaces.Values.Select(w=>{
            var tabs=publicAgentTabs.Values.Where(t=>t.Workspace==w.Id&&t.OwnerPersistent&&!t.PopupPending)
                .Select(t=>{Uri uri;return OwnerUrl(Stored694(t),out uri)?new Dictionary<string,object>{{"id",t.Id},{"origin",uri.GetLeftPart(UriPartial.Authority)+"/"},{"protected_address",Protect41(uri,t.Id)},{"agent_temporary",t.AgentTemporary692}}:null;})
                .Where(x=>x!=null).ToArray();
            return new Dictionary<string,object>{{"workspace",w.Id},{"selected",tabs.Any(t=>(string)t["id"]==w.SelectedId)?w.SelectedId:null},{"tabs",tabs}};
        }).ToArray();
        var doc=new Dictionary<string,object>{{"version",2},{"active",agentWorkspaces.ContainsKey(activeWorkspace)?activeWorkspace:lastOwnerGroup},{"groups",rows}};
        string tmp=ownerManifestPath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(f,new System.Text.UTF8Encoding(false))){
                writer.Write(json.Serialize(doc));writer.Flush();f.Flush(true);
            }
            if(File.Exists(ownerManifestPath))File.Replace(tmp,ownerManifestPath,null);else File.Move(tmp,ownerManifestPath);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }

    private void LoadOwnerTabs()
    {
        if(!File.Exists(ownerManifestPath)){
            // One-way migration of former public root descriptors only.
            foreach(var t in publicAgentTabs.Values){t.Manual=true;t.OwnerPersistent=true;t.ManualProfile=OwnerGroupProfile(t.Workspace);}
            return;
        }
        var file=new FileInfo(ownerManifestPath);
        if((file.Attributes&FileAttributes.ReparsePoint)!=0||file.Length>1048576)throw new InvalidOperationException();
        var doc=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(ownerManifestPath));
        object v,rows;
        if(doc==null||!doc.TryGetValue("version",out v)||Convert.ToInt32(v)!=2||!doc.TryGetValue("groups",out rows)||!(rows is System.Collections.IEnumerable))throw new InvalidOperationException();
        var seen=new HashSet<string>();var groups=new HashSet<string>();int count=0;
        var staged=new List<PublicAgentTab>();var selections=new Dictionary<string,string>();
        foreach(object item in (System.Collections.IEnumerable)rows){
            var row=item as Dictionary<string,object>;AgentWorkspace w;
            if(row!=null&&!agentWorkspaces.ContainsKey(AgentString(row,"workspace")??"")&&row.ContainsKey("tabs")&&row["tabs"] is System.Collections.IEnumerable&&!((System.Collections.IEnumerable)row["tabs"]).Cast<object>().Any())continue;
            if(row==null||!groups.Add(AgentString(row,"workspace"))||!agentWorkspaces.TryGetValue(AgentString(row,"workspace"),out w)||groups.Count>65)throw new InvalidOperationException();
            object entries;if(!row.TryGetValue("tabs",out entries)||!(entries is System.Collections.IEnumerable))throw new InvalidOperationException();
            foreach(object entry in (System.Collections.IEnumerable)entries){
                var r=entry as Dictionary<string,object>;Uri u;
                if(r==null||++count>32||!OwnerUrl(AgentString(r,"origin"),out u)||u.AbsolutePath!="/"||u.Query!=""||u.Fragment!="")throw new InvalidOperationException();
                string id=AgentString(r,"id");var bits=id==null?new string[0]:id.Split(':');
                if(bits.Length!=3||bits[0]!="ordinary"||(bits[1]!=OwnerWorkspace&&!ValidAgentId(bits[1]))||!ValidAgentId(bits[2])||!seen.Add(id))throw new InvalidOperationException();
                u=Restore41(u,id,AgentString(r,"protected_address"));
                object provenance692;
                var t=new PublicAgentTab{Id=id,Key=w.Id+"|manual|"+bits[2],Workspace=w.Id,Url=u.AbsoluteUri,State="restored",Manual=true,OwnerPersistent=true,ManualProfile=OwnerGroupProfile(w.Id),AgentTemporary692=(!w.Id.Equals(OwnerWorkspace)&&bits[1]==w.Id&&r.TryGetValue("agent_temporary",out provenance692)&&provenance692 is bool&&(bool)provenance692)};
                staged.Add(t);
                if(AgentString(row,"selected")==id)selections[w.Id]=id;
            }
        }
        foreach(var t in publicAgentTabs.Values)display.Children.Remove(t.Frame);
        publicAgentTabs.Clear();
        foreach(var w in agentWorkspaces.Values){w.SelectedId=null;w.Closed=false;}
        foreach(var t in staged){
            t.Frame=new Border{Child=Text("Вкладка готова к открытию",15,Brushes.Black),Visibility=Visibility.Collapsed};
            display.Children.Add(t.Frame);publicAgentTabs.Add(t.Key,t);
            var w=agentWorkspaces[t.Workspace];if(w.SelectedId==null)w.SelectedId=t.Id;
        }
        foreach(var p in selections)agentWorkspaces[p.Key].SelectedId=p.Value;
        var active=AgentString(doc,"active");if(active!=null&&agentWorkspaces.ContainsKey(active))lastOwnerGroup=active;
    }

    private string OwnerMessage(string code)
    {
        switch(code){
            case "copy_busy":return "Копия уже открывается.";
            case "copy_save_failed":return "Не удалось сохранить копию. Исходная вкладка не изменена.";
            case "copy_open_failed":return "Не удалось открыть копию.";
            case "copy_created":return "Копия открыта. Исходная вкладка сохранена.";
            case "copy_reused":return "Эта страница уже открыта в выбранной группе.";
            case "move_tab_loading":case "move_popup_pending":case "move_popup_blank":case "move_source_url_unsettled":case "move_core_missing":return "Вкладка ещё открывается. Дождитесь загрузки.";
            case "move_no_tab":return "Выберите вкладку для переноса.";
            case "move_no_other_group":return "Создайте ещё одну группу.";
            case "move_no_available_target":return "Нет доступной другой группы.";
            case "move_same_group":return "Вкладка уже находится в этой группе.";
            case "move_target_missing":return "Перетащите вкладку на название другой группы.";
            case "move_source_closed":case "move_target_closed":return "Группа закрыта.";
            case "move_source_busy":case "move_target_busy":case "move_agent_running":case "move_queue_busy":case "move_tab_quarantined":return "Вкладка или группа занята. Повторите позже.";
            case "move_not_owner_tab":case "move_profile_mismatch":return "Эту вкладку нельзя переносить между личными группами.";
            case "move_core_unavailable":case "move_tab_missing":case "move_source_group_missing":return "Вкладка больше недоступна. Выберите её заново.";
            case "move_target_key_collision":return "Перенос невозможен: вкладка с таким идентификатором уже существует.";
            case "move_owner_not_foreground":case "drag_owner_not_foreground":case "drag_foreground_lost":case "group_owner_not_foreground":return "Перенос доступен в активном окне браузера.";
            case "move_selection_changed":return "Выбранная вкладка изменилась. Откройте меню переноса заново.";
            case "move_stopping":return "Браузер закрывается.";
            case "drag_capture_failed":case "drag_capture_lost":return "Перетаскивание прервано. Повторите попытку.";
            case "drag_cancelled":return "Перетаскивание отменено.";
            case "move_save_failed":return "Не удалось сохранить перенос. Вкладка осталась в прежней группе.";
            case "move_targets_ready":return "Выберите группу назначения.";
            case "move_complete_no_grant":case "menu_move_complete":case "drag_move_complete":return "Перенос выполнен.";
            case "popup_move_ready":case "owner_navigation_completed":return "Вкладка готова.";
            case "popup_attached":return "Открыта новая вкладка.";
            case "popup_no_user_gesture":return "Автоматическое всплывающее окно заблокировано.";
            case "popup_not_owner_foreground":case "popup_owner_changed":return "Открытие новой вкладки доступно только в активном окне.";
            case "popup_source_not_selected_or_ready":case "popup_source_changed":return "Исходная вкладка изменилась или ещё загружается.";
            case "popup_scheme_denied":case "navigation_scheme_denied":return "Этот адрес не разрешён.";
            case "popup_limit_or_busy":return "Достигнут предел вкладок или открытие уже выполняется.";
            case "popup_blank_waiting":return "Ожидается адрес новой вкладки.";
            case "popup_blank_expired":case "popup_navigation_timeout":return "Новая вкладка не загрузилась вовремя.";
            case "menu_not_owner_foreground_or_ready":return "Меню доступно в активной готовой вкладке.";
            case "menu_no_allowed_link":return "На этом месте нет разрешённой ссылки.";
            case "group_created":return "Группа создана.";
            case "group_create_unavailable":return "Не удалось создать группу.";
            case "group_save_failed":case "selection_save_failed":case "close_save_failed":case "navigation_save_failed":case "popup_cleanup_save_failed":return "Не удалось сохранить состояние браузера.";
            case "navigation_failed":case "owner_navigation_failed":case "webview_init_failed":case "popup_create_failed":case "popup_attach_failed":return "Не удалось открыть страницу.";
            case "navigation_completion_old_id":case "navigation_source_not_ready":return "Ожидается завершение перехода.";
            default:return "Действие недоступно. Повторите попытку.";
        }
    }

    private void OwnerDiagnostic(string code)
    {
        // Fixed reason codes only, not URL, title, DOM, account or exception.
        int n;ownerDiagnostics.TryGetValue(code,out n);ownerDiagnostics[code]=Math.Min(100000,n+1);
        if(ownerAddressStatus!=null)ownerAddressStatus.Text=OwnerMessage(code);
        if(ownerAcceptance)Emit(new Dictionary<string,object>{{"event","owner_diagnostic"},{"code",code}});
    }

    private PublicAgentTab DescribePublicTab(string url,AgentWorkspace w)
    {
        string key=AgentTabKey(url,w.Id);
        PublicAgentTab tab;
        if(publicAgentTabs.TryGetValue(key,out tab))return tab;
        tab=new PublicAgentTab{Key=key,Id="ordinary:"+w.Id+":"+Guid.NewGuid().ToString("N"),Workspace=w.Id,Url=url,State="restored",Manual=!agentParallelTest,OwnerPersistent=!agentParallelTest,ManualProfile=!agentParallelTest?OwnerGroupProfile(w.Id):null};
        tab.Frame=new Border{Child=Text("Вкладка готова к открытию",15,Brushes.Black),Visibility=Visibility.Collapsed};
        display.Children.Add(tab.Frame);
        publicAgentTabs.Add(key,tab);
        if(String.IsNullOrEmpty(w.SelectedId))w.SelectedId=tab.Id;
        return tab;
    }

    private void LoadWorkspaceTabs()
    {
        workspaceTabsReady=false;
        if(!agentParallelTest&&ownerManifestPath!=null&&File.Exists(ownerManifestPath)){workspaceTabsReady=true;return;}
        if(File.Exists(workspaceTabsPath)){
            var f=new FileInfo(workspaceTabsPath);
            if((f.Attributes&FileAttributes.ReparsePoint)!=0||f.Length>131072)throw new InvalidOperationException();
            var rows=json.Deserialize<Dictionary<string,object>[]>(File.ReadAllText(workspaceTabsPath));
            if(rows==null||rows.Length>65)throw new InvalidOperationException();
            var seen=new HashSet<string>();
            foreach(var row in rows){
                string id=AgentString(row,"workspace");AgentWorkspace w;
                if(id==null||!seen.Add(id)||!agentWorkspaces.TryGetValue(id,out w))continue;
                object raw;
                if(!row.TryGetValue("urls",out raw)||!(raw is System.Collections.IEnumerable)||raw is string)continue;
                var approved=((System.Collections.IEnumerable)raw).Cast<object>().Select(x=>x as string)
                    .Where(AgentRouteAllowed).Distinct().Take(PublicAgentSites.Length).ToArray();
                var selectedUrl=AgentString(row,"selected");
                bool closed=row.TryGetValue("closed",out raw)&&raw is bool&&(bool)raw;
                if(closed){w.Closed=true;w.SavedUrls.AddRange(approved);w.RestoreSelectionUrl=approved.Contains(selectedUrl)?selectedUrl:null;continue;}
                foreach(string url in approved){
                    var t=DescribePublicTab(url,w);
                    if(url==selectedUrl)w.SelectedId=t.Id;
                }
            }
        }
        workspaceTabsReady=true;
    }

    private string TabCaption(PublicAgentTab tab)
    {
        if(tab.PopupPending||tab.PopupBlankAllowed)return "Новая вкладка";
        if(tab.OwnerPersistent&&!String.IsNullOrWhiteSpace(tab.OwnerTitle))return tab.OwnerTitle;
        Uri uri;string host=Uri.TryCreate(tab.Url,UriKind.Absolute,out uri)&&!String.IsNullOrEmpty(uri.Host)?uri.Host:"Вкладка";
        // Same-host pages without a document title remain distinguishable.
        if(tab.OwnerPersistent&&publicAgentTabs.Values.Count(t=>t.Workspace==tab.Workspace&&Uri.TryCreate(t.Url,UriKind.Absolute,out uri)&&uri.Host==host)>1)
            return host+" · "+tab.Id.Substring(tab.Id.Length-5);
        return host;
    }
    private void UpdateTabButton(Button button,PublicAgentTab tab,bool side)
    {
        bool selectedTab=activeWorkspace==tab.Workspace&&agentWorkspaces[tab.Workspace].SelectedId==tab.Id;
        string title=TabCaption(tab);
        var card694=new StackPanel();card694.Children.Add(Badge694(tab.Id));card694.Children.Add(new TextBlock{Text=(selectedTab?"●  ":"")+title,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=side?170:240});button.Content=card694;
        button.ToolTip=title;
        button.BorderBrush=selectedTab?Brushes.White:Brushes.Transparent;button.Background=selectedTab?new SolidColorBrush(Color.FromRgb(45,99,150)):Surface;
        button.FontWeight=selectedTab?FontWeights.SemiBold:FontWeights.Normal;
        System.Windows.Automation.AutomationProperties.SetName(button,(selectedTab?"Активная вкладка · ":"Вкладка · ")+title);
    }
    // Локальная индикация. Нет чтения DOM или смены вкладки по таймеру.
    sealed class Signal694 {
        public string route{get;set;} public string kind{get;set;} public string stamp{get;set;}
        public string ticket{get;set;} public string reason{get;set;} public string state{get;set;} public int ttl{get;set;}
    }
    sealed class Feed694 {public string at{get;set;} public Signal694[] rows{get;set;}}
    readonly DispatcherTimer pulse693=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
    Signal694[] signals694=new Signal694[0];
    HashSet<string> notified694=new HashSet<string>();
    System.Windows.Forms.NotifyIcon tray694;
    WebView2 monitor694;
    bool sending694;
    string lastRoutes694="";
    string Site694(PublicAgentTab t){
        Uri u;return Uri.TryCreate(t.Url,UriKind.Absolute,out u)?u.IdnHost:"Вкладка";
    }
    static double Age694(string stamp){
        DateTimeOffset d;
        return DateTimeOffset.TryParse(stamp,out d)?(DateTimeOffset.UtcNow-d).TotalSeconds:Double.MaxValue;
    }
    static bool Fresh694(Signal694 x,double age){
        if(x==null||String.IsNullOrEmpty(x.route)||age<0||age>=12)return false;
        if(x.kind=="reserved"||x.kind=="waiting")return age<x.ttl;
        var delta=Age694(x.stamp);
        return x.kind=="running"||delta>=0&&delta<((x.kind=="recent"||x.kind=="verify")?45:x.kind=="error"?30:0);
    }
    async void Poll694(Button monitor,Button banner){
        signals694=new Signal694[0];
        if(stopping)return;
        try{
            var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeonaBrowserControl","journal693","activity694.json");
            var f=new FileInfo(path);
            if(f.Exists&&f.Length<300000&&(DateTime.UtcNow-f.LastWriteTimeUtc).TotalSeconds<12&&(f.Attributes&FileAttributes.ReparsePoint)==0){
                var doc=json.Deserialize<Feed694>(File.ReadAllText(path));
                double age=Age694(doc.at);
                signals694=doc.rows.Where(x=>Fresh694(x,age)).ToArray();
            }
        }catch{}
        var tickets=signals694.Where(x=>x.kind=="waiting").ToArray();
        banner.Visibility=tickets.Length==0?Visibility.Collapsed:Visibility.Visible;
        banner.Content="  Нужна помощь  ·  "+tickets.Length+"   →   Открыть запросы  ";
        monitor.Content=tickets.Length==0?"◉ MCP · Активность":"◉ MCP · Активность   🔔 "+tickets.Length;
        foreach(var x in tickets.Where(x=>x.state=="pending"&&x.ticket!=null&&notified694.Add(x.ticket))){
            try{
                if(tray694==null){
                    tray694=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.SystemIcons.Information,Text="Neona Browser",Visible=true};
                    tray694.BalloonTipClicked+=(o,e)=>window.Dispatcher.BeginInvoke(new Action(()=>{
                        if(stopping)return;
                        if(window.WindowState==WindowState.Minimized)window.WindowState=WindowState.Normal;
                        window.Activate();if(OwnerUiAllowed())Help694();
                    }));
                }
                tray694.ShowBalloonTip(6000,"Neona · Нужна помощь","Помощник ждёт вашей проверки. Открыть запросы.",System.Windows.Forms.ToolTipIcon.Info);
            }catch{}
        }
        if(monitor694==null||sending694)return;
        try{
            var core=monitor694.CoreWebView2;
            if(core==null||!MonitorUrl685Allowed(core.Source)||!TunnelPanel.Local(18788))return;
            var routes=json.Serialize(new{groups=agentWorkspaces.Values.Where(w=>!w.Closed).ToDictionary(w=>w.Id,w=>w.Label),
              tabs=publicAgentTabs.Values.Where(t=>t.OwnerPersistent&&!t.PopupPending&&agentWorkspaces.ContainsKey(t.Workspace)&&!agentWorkspaces[t.Workspace].Closed).ToDictionary(t=>t.Id,t=>Site694(t))});
            if(routes==lastRoutes694)return;
            sending694=true;
            if(await core.ExecuteScriptAsync("typeof window.routes694==='function' && (window.routes694("+routes+"),true)")=="true")lastRoutes694=routes;
        }catch{}finally{sending694=false;}
    }
    void Attach694(StackPanel heading,Button monitor){
        var banner=new Button{Visibility=Visibility.Collapsed,Background=Brushes.Gold,Foreground=Brushes.Black,FontWeight=FontWeights.Bold,Padding=new Thickness(5)};
        banner.Click+=(o,e)=>{if(OwnerUiAllowed())Help694();};
        heading.Children.Insert(1,banner);
        pulse693.Tick+=(o,e)=>Poll694(monitor,banner);pulse693.Start();
        window.Closed+=(o,e)=>{pulse693.Stop();if(tray694!=null)tray694.Dispose();};
    }
    TextBlock Badge694(string route,bool group=false){
        var tag=new TextBlock{Visibility=Visibility.Collapsed,FontSize=11,FontWeight=FontWeights.Bold,Padding=new Thickness(4,1,4,1),Foreground=Brushes.Black,HorizontalAlignment=HorizontalAlignment.Left};
        EventHandler tick=(sender,args)=>{
            var matches=signals694.Where(x=>x.route==route||group&&x.route.StartsWith("ordinary:"+route+":",StringComparison.Ordinal)).OrderBy(x=>x.kind=="waiting"?0:x.kind=="running"?1:(x.kind=="error"||x.kind=="verify")?2:x.kind=="recent"?3:4).ThenBy(x=>Age694(x.stamp)).ToArray();
            var first=matches.FirstOrDefault();
            tag.Visibility=first==null?Visibility.Collapsed:Visibility.Visible;
            if(first==null)return;
            var k=first.kind;
            DateTimeOffset date;
            string at=DateTimeOffset.TryParse(first.stamp,out date)?date.LocalDateTime.ToString("HH:mm:ss"):"";
            string label=k=="waiting"?"Ждёт помощи":k=="running"?"ИИ работает":k=="reserved"?"Доступ закреплён":k=="verify"?"Проверьте результат":k=="error"?"Ошибка":"Недавно работал";
            tag.Background=(k=="waiting"||k=="verify")?Brushes.Gold:k=="running"?Brushes.MediumTurquoise:k=="error"?Brushes.LightSalmon:k=="reserved"?Brushes.LightGray:Brushes.LightSkyBlue;
            var last=matches.Where(x=>x.stamp!=null).OrderBy(x=>Age694(x.stamp)).FirstOrDefault()??first;var tab=group?publicAgentTabs.Values.FirstOrDefault(t=>t.Id==last.route):null;
            string suffix=tab==null?"":" · "+Site694(tab);
            tag.Text=(group?matches.Where(x=>x.route!=route||matches.Length==1).Select(x=>x.route).Distinct().Count()+" · ":"")+label+(group?suffix:" "+at);
            tag.TextTrimming=TextTrimming.CharacterEllipsis;tag.ToolTip=label+" "+at+suffix+(k=="recent"&&matches.Any(x=>x.kind=="reserved")?" · доступ закреплён":"");
        };
        tag.Loaded+=(o,e)=>{pulse693.Tick-=tick;pulse693.Tick+=tick;tick(null,null);};
        tag.Unloaded+=(o,e)=>pulse693.Tick-=tick;
        return tag;
    }
    void RunOwner694(string mode,string input,Window surface=null){
        if(surface==null?!OwnerUiAllowed():!OwnerDialogUiAllowed694(surface))return;
        try{
            if(mode=="respond"&&!TunnelPanel.Local(18787))throw new IOException();
            string dir=AppDomain.CurrentDomain.BaseDirectory,script=Path.Combine(dir,"LocalTools.py");
            using(var file=File.Open(script,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var hash=System.Security.Cryptography.SHA256.Create()){
                if(BitConverter.ToString(hash.ComputeHash(file)).Replace("-","").ToLowerInvariant()!="14c6055891d4effbdd6671468889931e58aa270ada53a85d308394954e980ded")throw new IOException();
                var start=new System.Diagnostics.ProcessStartInfo(Bundle(@"runtime\python.exe"),"-I \""+script+"\" "+mode){WorkingDirectory=dir,UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true};
                using(var child=System.Diagnostics.Process.Start(start)){child.StandardInput.WriteLine(input);child.StandardInput.Close();}
            }
        }catch{MessageBox.Show(window,"Не удалось открыть локальное окно владельца.");}
    }
    bool RouteAllowed694(PublicAgentTab t){
        try{
            if(t==null||!agentWorkspaces.ContainsKey(t.Workspace)||t.Workspace==OwnerWorkspace)return false;
            string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeonaBrowserControl",t.Workspace+".mode");
            return !File.Exists(path)||new[]{"0","1","3"}.Contains(File.ReadAllText(path).Trim());
        }catch{return false;}
    }
    void Help694(Window surface=null){
        if(surface==null?!OwnerUiAllowed():!OwnerDialogUiAllowed694(surface))return;
        if(helpWindow694!=null){helpWindow694.Activate();return;}
        var dlg=new Window{Owner=surface??window,Title="Neona · Помощь",Width=520,Height=420,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var stack=new StackPanel{Margin=new Thickness(18)};
        dlg.Content=new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var why=new Dictionary<string,string>{{"captcha","Пройдите проверку на сайте вручную"},{"login_required","Войдите в профиль вручную"},{"human_check","Проверьте страницу вручную"},{"verify_effect","Проверьте результат последнего действия"},{"agent_review","Нужна проверка другим помощником"}};
        var labels=new List<Action>();
        foreach(var x in signals694.Where(y=>y.kind=="waiting")){
            string reason;if(!why.TryGetValue(x.reason??"",out reason))continue;
            var t=publicAgentTabs.Values.FirstOrDefault(v=>v.Id==x.route&&v.OwnerPersistent&&!v.PopupPending);
            bool slot=views.ContainsKey(x.route);
            if(!slot&&!RouteAllowed694(t))continue;
            var name=slot?x.route.Split(':')[0].ToUpperInvariant()+(x.route.EndsWith(":work")?" · Рабочий профиль":" · Личный профиль"):agentWorkspaces[t.Workspace].Label+" · "+Site694(t)+" · вкладка "+(1+publicAgentTabs.Values.Where(v=>v.Workspace==t.Workspace).ToList().IndexOf(t));
            stack.Children.Add(new TextBlock{Text=name+"\n"+reason,TextWrapping=TextWrapping.Wrap,FontSize=16,Margin=new Thickness(0,10,0,4)});
            var state=new TextBlock{TextWrapping=TextWrapping.Wrap};stack.Children.Add(state);
            var buttons=new WrapPanel();stack.Children.Add(buttons);
            var jump=new Button{Content="Показать вкладку",Padding=new Thickness(9,5,9,5)};
            var accept=new Button{Content="Принять с кодом…",Padding=new Thickness(9,5,9,5)};
            buttons.Children.Add(jump);buttons.Children.Add(accept);
            Func<bool> valid=()=>signals694.Any(y=>y.ticket==x.ticket&&y.route==x.route&&y.kind=="waiting")&&
                (slot?views.ContainsKey(x.route)&&views[x.route]!=null&&views[x.route].CoreWebView2!=null&&WorkingUrlAllowed(x.route,views[x.route].CoreWebView2.Source):
                OwnerTabStillPresent(t)&&RouteAllowed694(t)&&t.State=="loaded"&&!MessengerTabBlocked672(t)&&!agentWorkspaces[t.Workspace].Closed&&!agentWorkspaces[t.Workspace].Busy);
            labels.Add(()=>{
                var current=signals694.FirstOrDefault(y=>y.ticket==x.ticket);
                jump.IsEnabled=valid();accept.IsEnabled=jump.IsEnabled&&current!=null&&current.state=="pending";
                state.Text=current==null?"Запрос завершён, истёк или связь потеряна":current.state=="accepted"?"Принято · продолжите в окне получателя":"Ожидает принятия · осталось до "+current.ttl+" с";
            });
            jump.Click+=(o,e)=>{
                if(!OwnerDialogUiAllowed694(dlg)||!valid())return;
                dlg.Close();if(monitorWindow685!=null)monitorWindow685.Close();window.Activate();
                if(!OwnerUiAllowed())return;
                if(slot)Select(x.route);else ShowPublicAgentTab(t,true);
            };
            accept.Click+=(o,e)=>{if(OwnerDialogUiAllowed694(dlg)&&valid())RunOwner694("respond",x.ticket+" "+x.route,dlg);};
        }
        if(labels.Count==0)stack.Children.Add(new TextBlock{Text="Сейчас нет доступных запросов помощи."});
        EventHandler refresh=(o,e)=>{foreach(var f in labels)f();};
        helpWindow694=dlg;pulse693.Tick+=refresh;dlg.Closed+=(o,e)=>{pulse693.Tick-=refresh;if(ReferenceEquals(helpWindow694,dlg))helpWindow694=null;};refresh(null,null);dlg.Show();
    }
    private Button CreateOwnerTabButton(PublicAgentTab tab,bool side)
    {
        var button=new NeonaButton617{Tag=side?"SiteRow618":null,Padding=side?new Thickness(6,5,6,5):new Thickness(12,7,12,7),
            Margin=side?new Thickness(0,1,0,1):new Thickness(0,0,4,0),
            HorizontalContentAlignment=HorizontalAlignment.Left,Foreground=White,BorderThickness=new Thickness(0)};
        System.Windows.Automation.AutomationProperties.SetAutomationId(button,(side?"NeonaGroupTab-":"NeonaTab-")+tab.Id);
        UpdateTabButton(button,tab,side);
        button.PreviewMouseLeftButtonDown+=(o,e)=>{
            if(!OwnerUiAllowed())return;armedDragTab=tab;armedFromBrowserStrip=!side;ownerDragStart=e.GetPosition(window);
        };
        button.Click+=async (sender,args)=>{if(OwnerUiAllowed())await RunUiWork(()=>ActivatePublicTab(tab));};
        return button;
    }
    private void UpdateOwnerTitle(PublicAgentTab tab)
    {
        if(stopping||!tab.OwnerPersistent||readonlyConnector||tab.View==null||tab.View.CoreWebView2==null)return;
        PublicAgentTab current;if(!publicAgentTabs.TryGetValue(tab.Key,out current)||!ReferenceEquals(current,tab))return;
        try{
            string title=tab.View.CoreWebView2.DocumentTitle??"";
            title=new string(title.Where(c=>!Char.IsControl(c)&&c!='\u202e'&&c!='\u202d').Take(160).ToArray()).Trim();
            // The title is in-memory owner UI only. Never persist or emit it.
            Uri u;if(Uri.TryCreate(title,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https"))title="";
            tab.OwnerTitle=title;
            Button row;if(groupTabRows.TryGetValue(tab.Id,out row))UpdateTabButton(row,tab,true);
            if(workspaceTabStrip!=null)foreach(var b in workspaceTabStrip.Children.OfType<Button>())
                if(System.Windows.Automation.AutomationProperties.GetAutomationId(b)=="NeonaTab-"+tab.Id)UpdateTabButton(b,tab,false);
        }catch{}
    }

    private void RenderWorkspaceTabs()
    {
        if(workspaceTabStrip==null)return;
        workspaceTabStrip.Children.Clear();
        AgentWorkspace w;
        if(!agentWorkspaces.TryGetValue(activeWorkspace,out w)||w.Closed){
            workspaceTabScroll.Visibility=Visibility.Collapsed;return;
        }
        var tabs=publicAgentTabs.Values.Where(t=>t.Workspace==w.Id).ToArray();
        workspaceTabScroll.Visibility=tabs.Length>0?Visibility.Visible:Visibility.Collapsed;
        foreach(var tab in tabs){
            var button=CreateOwnerTabButton(tab,false);
            workspaceTabStrip.Children.Add(button);
        }
    }

    private async Task ActivatePublicTab(PublicAgentTab tab)
    {
        PublicAgentTab current;AgentWorkspace w;
        if(stopping||!publicAgentTabs.TryGetValue(tab.Key,out current)||!Object.ReferenceEquals(current,tab)||
           !agentWorkspaces.TryGetValue(tab.Workspace,out w)||w.Closed||w.Busy)return;
        ShowPublicAgentTab(tab);
        if(MessengerTabBlocked672(tab))return;
        await EnsurePublicTab(tab);
    }

    private void FocusWorkspace(AgentWorkspace w)
    {
        Hide64();HideMoveTargets();activeWorkspace=w.Id;lastOwnerGroup=w.Id;groupExpansion[w.Id]=true;
        var active=publicAgentTabs.Values.FirstOrDefault(x=>x.Workspace==w.Id&&x.Id==w.SelectedId);
        if(active!=null){if(!w.Busy) { var ignored=RunUiWork(()=>ActivatePublicTab(active)); } else ShowPublicAgentTab(active);return;}
        foreach(var pair in frames)pair.Value.Visibility=Visibility.Collapsed;
        foreach(var tab in publicAgentTabs.Values)AgentTabVisibility(tab,false);
        summary.Text="Рабочая группа · "+w.Label+(w.Closed?" · закрыта":" · нет вкладок");
        if(ownerAddress!=null)ownerAddress.Text="";
        RefreshWorkspacePicker();
    }

    private void ShowPublicAgentTab(PublicAgentTab active,bool remote693=false)
    {
        var w=agentWorkspaces[active.Workspace];
        var previous=w.SelectedId;var priorGroup=activeWorkspace;
        bool adopted692=!remote693&&active.AgentTemporary692&&OwnerForeground();
        bool wasTemporary692=temporary4.Contains(active.Id);
        if(adopted692){active.AgentTemporary692=false;temporary4.Remove(active.Id);}
        w.SelectedId=active.Id;activeWorkspace=w.Id;lastOwnerGroup=w.Id;
        try{if(workspaceTabsReady&&!active.PopupPending&&(previous!=active.Id||priorGroup!=w.Id||adopted692))SaveWorkspaceTabs();}
        catch{if(adopted692){active.AgentTemporary692=true;if(wasTemporary692)temporary4.Add(active.Id);}w.SelectedId=previous;activeWorkspace=priorGroup;OwnerDiagnostic("selection_save_failed");return;}
        Hide64();HideMoveTargets();activeWorkspace=w.Id;groupExpansion[w.Id]=true;
        foreach(var pair in frames)pair.Value.Visibility=Visibility.Collapsed;
        bool blocked672=MessengerTabBlocked672(active);
        blockedView672=blocked672?active:null;
        foreach(var tab in publicAgentTabs.Values)AgentTabVisibility(tab,tab==active&&!blocked672);
        summary.Text=blocked672?MessengerOnlyMessage672:"Рабочая группа · "+w.Label+" · "+(active.PopupPending?"Новая вкладка":new Uri(active.Url).Host);
        if(blocked672&&ownerAddressStatus!=null)ownerAddressStatus.Text=MessengerOnlyMessage672;
        if(ownerAddress!=null)ownerAddress.Text=active.Url;
        RefreshWorkspacePicker();
        if(!readonlyConnector){
            Button row;
            if(groupTabRows.TryGetValue(active.Id,out row)){
                var selectedRow=row;
                window.Dispatcher.BeginInvoke(new Action(()=>{
                    if(!stopping&&SelectedOrdinaryTab()==active&&selectedRow.IsVisible)selectedRow.BringIntoView();
                }),DispatcherPriority.Loaded);
            }
        }
    }

    private void RefreshOwnerHandoff()
    {
        if(ownerHandoffTarget==null)return;
        var prior=ownerHandoffTarget.SelectedValue as string;
        var entries=agentWorkspaces.Values.Where(w=>w.Id!=OwnerWorkspace).Select(w=>
            new KeyValuePair<string,string>(w.Id,w.Label+" · "+w.Id)).ToArray();
        ownerHandoffTarget.ItemsSource=entries;
        ownerHandoffTarget.SelectedValue=prior;
    }


    // Owner-only policy. No data or tabs are deleted. The saved switch lives alongside the browser's local workspace settings.
    private bool ordinaryMessengerOnly672=true;
    private PublicAgentTab blockedView672;
    private CheckBox messengerOnlyCheck672;
    private const string MessengerOnlyMessage672="Соцсети доступны только через блок мессенджеров. Снимите галочку «Только блок мессенджеров», чтобы открыть обычную вкладку.";
    private string MessengerOnlyPath672(){return Path.Combine(root,"ordinary-messenger-only-v672.txt");}
    private static string MessengerService672(string address){
        Uri u;
        if(!Uri.TryCreate(address,UriKind.Absolute,out u)||(u.Scheme!="https"&&u.Scheme!="http")||u.UserInfo.Length!=0)return "";
        string host=u.IdnHost.TrimEnd('.').ToLowerInvariant();
        Func<string,bool> match=domain=>host==domain||host.EndsWith("."+domain,StringComparison.Ordinal);
        if(match("vk.ru")||match("vk.com")||match("vk.me")||match("vkontakte.ru"))return "vk";
        if(match("instagram.com")||match("instagr.am"))return "instagram";
        if(match("web.telegram.org")||match("t.me")||match("telegram.me")||match("telegram.dog"))return "telegram";
        if(match("whatsapp.com")||match("wa.me"))return "whatsapp";
        return "";
    }
    private static bool MessengerPolicy672(bool only,string address){return only&&MessengerService672(address)!="";}
    private bool MessengerBlocked672(string address){return MessengerPolicy672(ordinaryMessengerOnly672,address);}
    private bool MessengerTabBlocked672(PublicAgentTab tab){
        if(!ordinaryMessengerOnly672||tab==null||!tab.Manual||!tab.OwnerPersistent)return false;
        if(MessengerBlocked672(tab.Url))return true;
        try{return tab.View!=null&&tab.View.CoreWebView2!=null&&MessengerBlocked672(tab.View.CoreWebView2.Source);}catch{return false;}
    }
    private void LoadMessengerOnly672(){
        try{
            var path=MessengerOnlyPath672();
            bool value;
            if(File.Exists(path)&&bool.TryParse(File.ReadAllText(path).Trim(),out value))ordinaryMessengerOnly672=value;
        }catch{ordinaryMessengerOnly672=true;}
    }
    private bool SaveMessengerOnly672(bool value){
        string path=MessengerOnlyPath672(),temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(temp,value?"true":"false");
            if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
            return true;
        }catch{
            try{if(File.Exists(temp))File.Delete(temp);}catch{}
            return false;
        }
    }
    private void SetupMessengerOnly672(StackPanel panel){
        LoadMessengerOnly672();
        messengerOnlyCheck672=new CheckBox{Content=new TextBlock{Text="Только блок мессенджеров",TextWrapping=TextWrapping.Wrap},
          Foreground=White,IsChecked=ordinaryMessengerOnly672,Margin=new Thickness(1,5,0,6),
          ToolTip="ВК, Instagram, Telegram и WhatsApp: запрещает обычные вкладки (в том числе через MCP). Снимите галочку для прежнего режима. Вкладки и авторизация сохраняются."};
        System.Windows.Automation.AutomationProperties.SetAutomationId(messengerOnlyCheck672,"NeonaMessengerOnly672");
        RoutedEventHandler messengerChanged673=async (o,e)=>{
            bool next=messengerOnlyCheck672.IsChecked==true;
            if(next==ordinaryMessengerOnly672)return;
            if(!OwnerUiAllowed()||!SaveMessengerOnly672(next)){
                messengerOnlyCheck672.IsChecked=ordinaryMessengerOnly672;
                if(ownerAddressStatus!=null)ownerAddressStatus.Text="Не удалось сохранить режим мессенджеров.";
                return;
            }
            var shown=SelectedOrdinaryTab();var restore=blockedView672;
            ordinaryMessengerOnly672=next;
            if(next&&MessengerTabBlocked672(shown))ShowPublicAgentTab(shown);
            if(!next&&restore!=null&&OwnerTabStillPresent(restore)&&activeWorkspace==restore.Workspace&&
                agentWorkspaces[restore.Workspace].SelectedId==restore.Id&&!frames.Values.Any(f=>f.Visibility==Visibility.Visible)&&
                (miraFrame64==null||miraFrame64.Visibility!=Visibility.Visible)){
                await RunUiWork(()=>ActivatePublicTab(restore));
            }
            if(!next)blockedView672=null;
            if(ownerAddressStatus!=null)ownerAddressStatus.Text=next?"Соцсети: только через блок мессенджеров.":"Соцсети: оба режима доступны.";
            RefreshWorkspacePicker();
        };
        messengerOnlyCheck672.Checked+=messengerChanged673;
        messengerOnlyCheck672.Unchecked+=messengerChanged673;
        panel.Children.Add(messengerOnlyCheck672);
    }

    // Native WebView2 credential prompts, no app-level credential storage or MCP exposure.
    private bool nativePasswordSave677=true;
    private CheckBox nativePasswordSaveCheck677;
    private static bool PasswordSaveAllowed677(bool requested,bool persistent,bool production,bool isPrivate){
        return requested&&persistent&&production&&!isPrivate;
    }
    private bool PasswordProduction677(){return working&&!readonlyConnector&&!agentParallelTest&&!ownerAcceptance;}
    private string NativePasswordPreference677(){return Path.Combine(root,"native-password-save-v677.txt");}
    private void LoadNativePasswords677(){
        nativePasswordSave677=true;
        try{bool v;if(File.Exists(NativePasswordPreference677())&&bool.TryParse(File.ReadAllText(NativePasswordPreference677()).Trim(),out v))nativePasswordSave677=v;}
        catch{nativePasswordSave677=false;}
    }
    private bool SaveNativePasswords677(bool value){
        string path=NativePasswordPreference677(),tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(tmp,value?"true":"false");if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);return true;}
        catch{try{if(File.Exists(tmp))File.Delete(tmp);}catch{}return false;}
    }
    private bool ApplyNativePasswords677(CoreWebView2 core,bool persistent,bool sharedOrdinary=false){
        if(core==null)return true;
        try{
            bool desired=!sharedOrdinary&&PasswordSaveAllowed677(nativePasswordSave677,persistent,PasswordProduction677(),core.Profile.IsInPrivateModeEnabled);
            core.Settings.IsPasswordAutosaveEnabled=desired;
            return core.Settings.IsPasswordAutosaveEnabled==desired;
        }catch{return false;}
    }
    private bool IsCredentialSlot677(string key,CoreWebView2 core){
        return core!=null&&System.Text.RegularExpressions.Regex.IsMatch(key??"",@"^(?:vk|instagram|telegram|whatsapp|max):(?:work|personal)$")
            &&core.Profile.ProfileName==key.Replace(':','-');
    }
    private void SetupNativePasswords677(StackPanel panel){
        LoadNativePasswords677();
        nativePasswordSaveCheck677=new CheckBox{Content=new TextBlock{Text="Предлагать сохранение паролей",TextWrapping=TextWrapping.Wrap},
          Foreground=White,IsChecked=nativePasswordSave677,Margin=new Thickness(1,2,0,6),
          ToolTip="В обычных группах — общий менеджер и его предложение сохранить пароль. В отдельных мессенджерах — штатное сохранение WebView2. Отключение не удаляет уже сохранённые пароли."};
        System.Windows.Automation.AutomationProperties.SetAutomationId(nativePasswordSaveCheck677,"NeonaNativePasswordSave677");
        RoutedEventHandler changed=(o,e)=>{
            bool next=nativePasswordSaveCheck677.IsChecked==true;
            if(next==nativePasswordSave677)return;
            if(!OwnerUiAllowed()||!SaveNativePasswords677(next)){nativePasswordSaveCheck677.IsChecked=nativePasswordSave677;return;}
            nativePasswordSave677=next;
            bool ok=true;
            foreach(var pair in views.ToArray()){
                var c=pair.Value==null?null:pair.Value.CoreWebView2;
                if(IsCredentialSlot677(pair.Key,c)&&!ApplyNativePasswords677(c,true))ok=false;
            }
            foreach(var tab in publicAgentTabs.Values.ToArray()){
                var c=tab.View==null?null:tab.View.CoreWebView2;
                if(tab.OwnerPersistent&&c!=null&&!ApplyNativePasswords677(c,true,true))ok=false;
            }
            if(ownerAddressStatus!=null)ownerAddressStatus.Text=ok?(next?"Предлагать сохранение паролей: включено.":"Новые предложения сохранения паролей отключены."):"Настройка сохранена, часть профилей применит её при следующем открытии.";
        };
        nativePasswordSaveCheck677.Checked+=changed;
        nativePasswordSaveCheck677.Unchecked+=changed;
        panel.Children.Add(nativePasswordSaveCheck677);
    }

    private bool OwnerUrl(string value,out Uri uri)
    {
        uri=null;
        if(String.IsNullOrWhiteSpace(value)||value.Length>16384||value.Any(Char.IsControl))return false;
        string raw=value.Trim();
        if(!raw.Contains("://"))raw="https://"+raw;
        Uri parsed;
        if(!Uri.TryCreate(raw,UriKind.Absolute,out parsed)||(parsed.Scheme!="https"&&parsed.Scheme!="http")||
            parsed.UserInfo.Length!=0||String.IsNullOrEmpty(parsed.Host)||parsed.AbsoluteUri.Length>16384||(parsed.Scheme=="http"&&parsed.AbsoluteUri.Length>2048))return false;
        if((agentParallelTest||ownerAcceptance)&&(parsed.Scheme!="http"||parsed.Host!="127.0.0.1"||
            parsed.Port!=new Uri(baseUrl).Port))return false;
        uri=parsed;return true;
    }

    private PublicAgentTab SelectedOrdinaryTab()
    {
        AgentWorkspace w;
        if(!agentWorkspaces.TryGetValue(activeWorkspace,out w)||w.Closed)return null;
        return publicAgentTabs.Values.FirstOrDefault(t=>t.Workspace==w.Id&&t.Id==w.SelectedId&&t.Frame.Visibility==Visibility.Visible);
    }
    private PublicAgentTab SelectedManualTab()
    {
        var t=SelectedOrdinaryTab();return t!=null&&t.Manual?t:null;
    }
    // Shared decision for the menu, native in-window drag and the commit.
    // The string is a closed set of reason codes; no page/identity data.
    private string MoveSourceReason(PublicAgentTab t)
    {
        if(stopping)return "move_stopping";
        if(t==null)return "move_no_tab";
        PublicAgentTab current;AgentWorkspace source;
        if(!publicAgentTabs.TryGetValue(t.Key,out current)||!ReferenceEquals(t,current))return "move_tab_missing";
        if(!agentWorkspaces.TryGetValue(t.Workspace,out source))return "move_source_group_missing";
        if(source.Closed)return "move_source_closed";
        if(source.Busy)return "move_source_busy";
        if(!t.Manual||!t.OwnerPersistent)return "move_not_owner_tab";
        if(t.PopupPending)return "move_popup_pending";
        if(t.PopupBlankAllowed)return "move_popup_blank";
        if(agentRunning.Contains(t.Key))return "move_agent_running";
        if(agentQuarantined.Contains(t.Key))return "move_tab_quarantined";
        if(agentQueues.ContainsKey(t.Key)&&agentQueues[t.Key].Count!=0)return "move_queue_busy";
        if(t.State!="loaded"&&t.State!="failed"&&t.State!="restored")return "move_tab_loading";
        var core=t.View==null?null:t.View.CoreWebView2;
        if(core==null&&t.State=="loaded")return "move_core_missing";
        if(core!=null){
            try{
                if(core.Profile.ProfileName!=OwnerGroupProfile(t.Workspace)||core.Profile.IsInPrivateModeEnabled||
                   ownerWebEnvironment==null||
                   !String.Equals(core.Environment.UserDataFolder,ownerWebEnvironment.UserDataFolder,StringComparison.OrdinalIgnoreCase))
                    return "move_profile_mismatch";
            }catch{return "move_core_unavailable";}
        }
        return null;
    }
    private string MoveTargetReason(PublicAgentTab t,AgentWorkspace target)
    {
        if(t==null)return "move_no_tab";
        AgentWorkspace current;
        if(target==null||!agentWorkspaces.TryGetValue(target.Id,out current)||!ReferenceEquals(target,current))return "move_target_missing";
        if(target.Id==t.Workspace)return "move_same_group";
        if(target.Closed)return "move_target_closed";
        if(target.Busy)return "move_target_busy";
        string newKey=target.Id+"|manual|"+t.Id.Substring(t.Id.LastIndexOf(':')+1);
        if(publicAgentTabs.ContainsKey(newKey))return "move_target_key_collision";
        return null;
    }
    private bool CanOwnerMove(PublicAgentTab t){return MoveSourceReason(t)==null;}
    private AgentWorkspace[] MoveCandidates(PublicAgentTab t)
    {
        return agentWorkspaces.Values.Where(w=>MoveTargetReason(t,w)==null).OrderBy(w=>w.Label).ThenBy(w=>w.Id).ToArray();
    }
    private void RefreshNavigationButtons()
    {
        if(historyBack==null)return;
        var t=SelectedOrdinaryTab();
        var core=t!=null&&t.State=="loaded"&&t.View!=null?t.View.CoreWebView2:null;
        bool usable=core!=null&&!agentRunning.Contains(t.Key)&&!agentQuarantined.Contains(t.Key);
        bool slotUsable=!String.IsNullOrEmpty(selected)&&views.ContainsKey(selected)&&
            views[selected].CoreWebView2!=null&&!readonlyConnector;
        var slotCore=slotUsable?views[selected].CoreWebView2:null;
        historyBack.IsEnabled=usable&&core.CanGoBack || slotUsable&&slotCore.CanGoBack;
        historyForward.IsEnabled=usable&&core.CanGoForward || slotUsable&&slotCore.CanGoForward;
        if(historyReload!=null)historyReload.IsEnabled=usable||slotUsable;
        // A selected owner tab can always explain why transfer is unavailable.
        // Never silently disable a button because the target list is empty.
        moveTabButton.IsEnabled=t!=null&&t.OwnerPersistent&&t.Manual&&!readonlyConnector;
        if(copyTabButton!=null)copyTabButton.IsEnabled=moveTabButton.IsEnabled;
        if(returnMoveButton!=null){
            AgentWorkspace previous;
            bool canReturn=t!=null&&t.OwnerPersistent&&!String.IsNullOrEmpty(t.PreviousGroup)&&agentWorkspaces.TryGetValue(t.PreviousGroup,out previous)&&t.PreviousGroup!=t.Workspace;
            returnMoveButton.Visibility=canReturn?Visibility.Visible:Visibility.Collapsed;
            returnMoveButton.IsEnabled=canReturn&&MoveSourceReason(t)==null&&MoveTargetReason(t,agentWorkspaces[t.PreviousGroup])==null;
            returnMoveButton.Content=canReturn?"Вернуть в «"+agentWorkspaces[t.PreviousGroup].Label+"»":"Вернуть вкладку";
        }
        // Keep the target chooser stable until explicitly changed or dismissed.
    }
    private void NavigateHistory(bool forward)
    {
        if(!OwnerUiAllowed())return;
        var t=SelectedOrdinaryTab();
        if(t==null && !String.IsNullOrEmpty(selected)&&views.ContainsKey(selected)){
            var slot=views[selected].CoreWebView2;
            if(slot!=null && (forward?slot.CanGoForward:slot.CanGoBack)){
                if(forward)slot.GoForward();else slot.GoBack();
            }
            return;
        }
        if(!CanOwnerMove(t))return;
        var core=t.View.CoreWebView2;
        if(forward?!core.CanGoForward:!core.CanGoBack)return;
        HideMoveTargets();RevokeManual(t);
        if(forward)core.GoForward();else core.GoBack();
    }

    private void ReloadCurrentTab()
    {
        if(!OwnerUiAllowed())return;
        var t=SelectedOrdinaryTab();
        if(t==null && !String.IsNullOrEmpty(selected)&&views.ContainsKey(selected)){
            ReloadWorkingSlot(selected);
            return;
        }
        if(t==null||t.View==null||t.View.CoreWebView2==null||
           t.State!="loaded"||agentRunning.Contains(t.Key)||agentQuarantined.Contains(t.Key))return;
        HideMoveTargets();
        RevokeManual(t);
        t.View.CoreWebView2.Reload();
        ownerAddressStatus.Text="Обновляю страницу…";
    }
    private void HideMoveTargets()
    {
        moveTabId=null;copyTargetMode=false;
        if(moveTargets!=null){moveTargets.Children.Clear();moveTargets.Visibility=Visibility.Collapsed;}
        if(moveTargetScroll!=null)moveTargetScroll.Visibility=Visibility.Collapsed;
    }
    private void ShowMoveTargets()
    {
        if(!OwnerUiAllowed()){OwnerDiagnostic("move_owner_not_foreground");return;}
        var t=SelectedOrdinaryTab();
        if(t==null){OwnerDiagnostic("move_no_tab");return;}
        if(moveTabId==t.Id&&!copyTargetMode){HideMoveTargets();return;}
        HideMoveTargets();moveTabId=t.Id;RenderMoveTargets(t);
    }
    private string CopySourceReason(PublicAgentTab t)
    {
        if(stopping)return "move_stopping";
        if(t==null)return "move_no_tab";
        PublicAgentTab current;AgentWorkspace w;Uri uri;
        if(!publicAgentTabs.TryGetValue(t.Key,out current)||!ReferenceEquals(t,current))return "move_tab_missing";
        if(!agentWorkspaces.TryGetValue(t.Workspace,out w)||w.Closed||w.Busy)return "move_source_closed";
        if(!t.OwnerPersistent||!t.Manual||t.PopupPending||t.PopupBlankAllowed)return "move_not_owner_tab";
        if(!OwnerUrl(t.Url,out uri))return "navigation_scheme_denied";
        if(agentRunning.Contains(t.Key)||agentQuarantined.Contains(t.Key)||
           (agentQueues.ContainsKey(t.Key)&&agentQueues[t.Key].Count!=0))return "move_queue_busy";
        return null;
    }
    private string CopyTargetReason(PublicAgentTab source,AgentWorkspace target)
    {
        if(source==null)return "move_no_tab";
        AgentWorkspace current;
        if(target==null||!agentWorkspaces.TryGetValue(target.Id,out current)||!ReferenceEquals(target,current))return "move_target_missing";
        if(source.Workspace==target.Id)return "move_same_group";
        if(target.Closed)return "move_target_closed";
        if(target.Busy)return "move_target_busy";
        return null;
    }
    private PublicAgentTab ExistingCopy(PublicAgentTab source,AgentWorkspace target)
    {
        return publicAgentTabs.Values.FirstOrDefault(t=>t.OwnerPersistent&&t.Manual&&t.Workspace==target.Id&&!t.PopupPending&&!t.PopupBlankAllowed&&String.Equals(t.Url,source.Url,StringComparison.Ordinal));
    }
    private void ShowCopyTargets()
    {
        if(!OwnerUiAllowed()){OwnerDiagnostic("move_owner_not_foreground");return;}
        var t=SelectedOrdinaryTab();
        if(t==null){OwnerDiagnostic("move_no_tab");return;}
        if(moveTabId==t.Id&&copyTargetMode){HideMoveTargets();return;}
        HideMoveTargets();moveTabId=t.Id;copyTargetMode=true;RenderCopyTargets(t);
    }
    private void RenderCopyTargets(PublicAgentTab t)
    {
        moveTargets.Children.Clear();
        var reason=CopySourceReason(t);
        var candidates=agentWorkspaces.Values.Where(w=>CopyTargetReason(t,w)==null).OrderBy(w=>w.Label).ThenBy(w=>w.Id).ToArray();
        moveTargets.Children.Add(Text("Открыть копию в группе:",12,White));
        if(reason!=null){moveTargets.Children.Add(Text(OwnerMessage(reason),11,Muted));OwnerDiagnostic(reason);}
        if(candidates.Length==0){moveTargets.Children.Add(Text("Нет доступной другой группы.",11,Muted));OwnerDiagnostic("move_no_available_target");}
        foreach(var w in candidates){
            var target=w;
            var button=GroupButton(w.Label+(ExistingCopy(t,w)!=null?" · уже открыта":""),"NeonaCopyTo-"+w.Id);
            button.IsEnabled=reason==null&&!copiesInProgress.Contains(w.Id+"|"+t.Url);
            button.Click+=async (o,e)=>{
                if(!OwnerUiAllowed()){OwnerDiagnostic("move_owner_not_foreground");return;}
                if(!copyTargetMode||moveTabId!=t.Id||!OwnerTabStillPresent(t)){OwnerDiagnostic("move_selection_changed");return;}
                await RunUiWork(async ()=>{await CopyOrdinaryTabCore(t,target);});
            };
            moveTargets.Children.Add(button);
        }
        moveTargets.Visibility=Visibility.Visible;moveTargetScroll.Visibility=Visibility.Visible;
    }
    // A copy is a fresh ordinary owner view in the same persistent profile.
    // It does not duplicate navigation history, DOM, opener grants or form state.
    private async Task<PublicAgentTab> CopyOrdinaryTabCore(PublicAgentTab source,AgentWorkspace target)
    {
        string reason=CopySourceReason(source)??CopyTargetReason(source,target);
        if(reason!=null){OwnerDiagnostic(reason);return null;}
        Uri uri;
        if(MessengerBlocked672(source.Url)){if(ownerAddressStatus!=null)ownerAddressStatus.Text=MessengerOnlyMessage672;return null;}
        if(!OwnerUrl(source.Url,out uri)){OwnerDiagnostic("navigation_scheme_denied");return null;}
        string address=uri.AbsoluteUri;
        string gate=target.Id+"|"+address;
        if(!copiesInProgress.Add(gate)){OwnerDiagnostic("copy_busy");return null;}
        PublicAgentTab copy=null;bool created=false;
        try{
            copy=ExistingCopy(source,target);
            if(copy==null){
                if(publicAgentTabs.Values.Count(t=>t.Manual)>=32){OwnerDiagnostic("popup_limit_or_busy");return null;}
                string id=Guid.NewGuid().ToString("N");
                copy=new PublicAgentTab{Key=target.Id+"|manual|"+id,Id="ordinary:"+target.Id+":"+id,Workspace=target.Id,
                    Url=address,State="restored",Manual=true,OwnerPersistent=true,ManualProfile=OwnerGroupProfile(target.Id)};
                copy.Frame=new Border{Child=Text("Открытие копии",15,Brushes.Black),Visibility=Visibility.Collapsed};
                display.Children.Add(copy.Frame);publicAgentTabs.Add(copy.Key,copy);created=true;
                try{SaveWorkspaceTabs();}catch{publicAgentTabs.Remove(copy.Key);display.Children.Remove(copy.Frame);OwnerDiagnostic("copy_save_failed");return null;}
            }
            groupExpansion[target.Id]=true;
            ShowPublicAgentTab(copy);
            await EnsurePublicTab(copy);
            if(stopping)return null;
            if(copy.View==null||copy.View.CoreWebView2==null){OwnerDiagnostic("copy_open_failed");return null;}
            if(moveConfirmation!=null&&SelectedOrdinaryTab()==copy)moveConfirmation.Text=created?"Копия открыта в «"+target.Label+"».":"Страница уже открыта в «"+target.Label+"».";
            OwnerDiagnostic(created?"copy_created":"copy_reused");
            return copy;
        }catch{OwnerDiagnostic("copy_open_failed");return null;}
        finally{copiesInProgress.Remove(gate);}
    }

    private void RenderMoveTargets(PublicAgentTab t)
    {
        moveTargets.Children.Clear();
        var reason=MoveSourceReason(t);
        var candidates=MoveCandidates(t);
        // Keep the destination names visible even while the source loads.
        if(reason!=null){moveTargets.Children.Add(Text(OwnerMessage(reason),11,Muted));OwnerDiagnostic(reason);}
        if(candidates.Length==0){
            string why=agentWorkspaces.Count<=1?"move_no_other_group":"move_no_available_target";
            moveTargets.Children.Add(Text(OwnerMessage(why),11,Muted));
            OwnerDiagnostic(why);
        }
        foreach(var w in candidates){
            var target=w;
            var b=GroupButton(w.Label,"NeonaMoveTo-"+w.Id);
            b.IsEnabled=reason==null;
            b.Click+=(o,e)=>MoveOrdinaryTab(t,target);
            moveTargets.Children.Add(b);
        }
        moveTargets.Visibility=Visibility.Visible;moveTargetScroll.Visibility=Visibility.Visible;
        if(reason==null&&candidates.Length>0)OwnerDiagnostic("move_targets_ready");
    }

    // Private WPF pointer-capture drag. No OLE DoDragDrop, external DataObject,
    // shell drag target or reliance on an OLE helper window's foreground.
    private void OwnerDragMove(object sender,System.Windows.Input.MouseEventArgs e)
    {
        if(armedDragTab==null&&draggedTab==null)return;
        if(!OwnerUiAllowed()){CancelOwnerDrag("drag_owner_not_foreground");return;}
        if(e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed){CancelOwnerDrag(null);return;}
        Point p=e.GetPosition(window);
        if(draggedTab==null){
            if(Math.Abs(p.X-ownerDragStart.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(p.Y-ownerDragStart.Y)<SystemParameters.MinimumVerticalDragDistance)return;
            var reason=armedFromBrowserStrip?CopySourceReason(armedDragTab):MoveSourceReason(armedDragTab);
            if(reason!=null){CancelOwnerDrag(reason);return;}
            draggedTab=armedDragTab;draggedFromBrowserStrip=armedFromBrowserStrip;armedDragTab=null;armedFromBrowserStrip=false;
            if(!System.Windows.Input.Mouse.Capture(window,System.Windows.Input.CaptureMode.Element)){
                CancelOwnerDrag("drag_capture_failed");return;
            }
        }
        e.Handled=true;
        var target=OwnerDragTarget(p);
        var copying=draggedFromBrowserStrip||(System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control)!=0;
        var deny=(copying?CopySourceReason(draggedTab):MoveSourceReason(draggedTab))??
            (copying?CopyTargetReason(draggedTab,target):MoveTargetReason(draggedTab,target));
        ClearDragHighlight();
        if(deny==null&&target!=null&&dropRows.TryGetValue(target.Id,out dragHighlight)){
            var panel=dragHighlight as Panel;
            if(panel!=null)panel.Background=new SolidColorBrush(Color.FromRgb(45,99,150));
        }
        window.Cursor=deny==null?(copying?System.Windows.Input.Cursors.Cross:System.Windows.Input.Cursors.SizeAll):System.Windows.Input.Cursors.No;
    }
    private AgentWorkspace OwnerDragTarget(Point p)
    {
        if(groupListScroll==null||!groupListScroll.IsVisible)return null;
        Point view=groupListScroll.TranslatePoint(new Point(0,0),window);
        if(p.X<view.X||p.X>view.X+groupListScroll.ActualWidth||
           p.Y<view.Y||p.Y>view.Y+groupListScroll.ActualHeight)return null;
        foreach(var pair in dropRows){
            var surface=pair.Value as FrameworkElement;
            if(surface==null||!surface.IsVisible)continue;
            Point corner=surface.TranslatePoint(new Point(0,0),window);
            if(p.X>=corner.X&&p.X<=corner.X+surface.ActualWidth&&
               p.Y>=corner.Y&&p.Y<=corner.Y+surface.ActualHeight){
                AgentWorkspace w;return agentWorkspaces.TryGetValue(pair.Key,out w)?w:null;
            }
        }
        foreach(var pair in groupDropSurfaces){
            var surface=pair.Value as FrameworkElement;
            if(surface==null||!surface.IsVisible)continue;
            Point corner=surface.TranslatePoint(new Point(0,0),window);
            if(p.X>=corner.X&&p.X<=corner.X+surface.ActualWidth&&
               p.Y>=corner.Y&&p.Y<=corner.Y+surface.ActualHeight){
                AgentWorkspace w;return agentWorkspaces.TryGetValue(pair.Key,out w)?w:null;
            }
        }
        return null;
    }
    private void ClearDragHighlight()
    {
        var panel=dragHighlight as Panel;
        if(panel!=null)panel.Background=Brushes.Transparent;
        dragHighlight=null;
    }
    private void CancelOwnerDrag(string reason)
    {
        armedDragTab=null;draggedTab=null;armedFromBrowserStrip=false;draggedFromBrowserStrip=false;ClearDragHighlight();
        if(window!=null){
            window.ClearValue(FrameworkElement.CursorProperty);
            releasingDrag=true;
            try{if(ReferenceEquals(System.Windows.Input.Mouse.Captured,window))window.ReleaseMouseCapture();}
            finally{releasingDrag=false;}
        }
        if(reason!=null)OwnerDiagnostic(reason);
    }
    private async void OwnerDragRelease(object sender,System.Windows.Input.MouseButtonEventArgs e)
    {
        if(draggedTab==null){armedDragTab=null;armedFromBrowserStrip=false;return;}
        e.Handled=true;
        var tab=draggedTab;var target=OwnerDragTarget(e.GetPosition(window));
        bool copy=draggedFromBrowserStrip||(System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control)!=0;
        string why=!OwnerUiAllowed()?"drag_owner_not_foreground":
            (copy?CopySourceReason(tab):MoveSourceReason(tab))??
            (copy?CopyTargetReason(tab,target):MoveTargetReason(tab,target));
        CancelOwnerDrag(null);
        if(why!=null){OwnerDiagnostic(why);return;}
        if(!OwnerUiAllowed()){OwnerDiagnostic("drag_owner_not_foreground");return;}
        if(copy){
            await RunUiWork(async ()=>{await CopyOrdinaryTabCore(tab,target);});
            return;
        }
        if(MoveOrdinaryTabCore(tab,target))OwnerDiagnostic("drag_move_complete");
    }
    private void MoveOrdinaryTab(PublicAgentTab tab,AgentWorkspace target)
    {
        if(!OwnerUiAllowed()){OwnerDiagnostic("move_owner_not_foreground");return;}
        if(moveTabId!=tab.Id||!OwnerTabStillPresent(tab)){OwnerDiagnostic("move_selection_changed");return;}
        if(MoveOrdinaryTabCore(tab,target))OwnerDiagnostic("menu_move_complete");
    }
    private void ReturnMovedTab()
    {
        if(!OwnerUiAllowed()){OwnerDiagnostic("move_owner_not_foreground");return;}
        var tab=SelectedOrdinaryTab();AgentWorkspace target;
        if(tab==null||String.IsNullOrEmpty(tab.PreviousGroup)||!agentWorkspaces.TryGetValue(tab.PreviousGroup,out target)){
            OwnerDiagnostic("move_target_missing");return;
        }
        if(MoveOrdinaryTabCore(tab,target))OwnerDiagnostic("menu_move_complete");
    }
    private bool MoveOrdinaryTabCore(PublicAgentTab tab,AgentWorkspace target,bool background=false)
    {
        string reason=MoveSourceReason(tab)??MoveTargetReason(tab,target);
        if(reason!=null){OwnerDiagnostic(reason);return false;}
        var source=agentWorkspaces[tab.Workspace];
        string oldKey=tab.Key,sourceSelection=source.SelectedId,targetSelection=target.SelectedId;
        string suffix=tab.Id.Substring(tab.Id.LastIndexOf(':')+1);
        string newKey=target.Id+"|manual|"+suffix;
        string newId="ordinary:"+target.Id+":"+suffix;
        if(publicAgentTabs.ContainsKey(newKey)){OwnerDiagnostic("move_target_key_collision");return false;}
        // WebView2 does NOT support switching a live controller's ProfileName.
        // Transfer the address ONLY. Dispose the source view and create a fresh
        // controller in the destination group's independent permanent profile.
        var moved=new PublicAgentTab{Key=newKey,Id=newId,Workspace=target.Id,
            Url=tab.Url,State="restored",Manual=true,OwnerPersistent=true,
            ManualProfile=OwnerGroupProfile(target.Id),PreviousGroup=source.Id,AgentTemporary692=background&&tab.AgentTemporary692};
        moved.Frame=new Border{Child=Text("Вкладка открывается в новой группе",15,Brushes.Black),Visibility=Visibility.Collapsed};
        display.Children.Add(moved.Frame);
        publicAgentTabs.Remove(oldKey);
        publicAgentTabs.Add(newKey,moved);
        if(source.SelectedId==tab.Id)source.SelectedId=publicAgentTabs.Values.Where(t=>t.Workspace==source.Id).Select(t=>t.Id).FirstOrDefault();
        if(!background||target.SelectedId==null)target.SelectedId=moved.Id;
        try{SaveWorkspaceTabs();}
        catch{
            publicAgentTabs.Remove(newKey);publicAgentTabs.Add(oldKey,tab);
            source.SelectedId=sourceSelection;target.SelectedId=targetSelection;
            display.Children.Remove(moved.Frame);
            OwnerDiagnostic("move_save_failed");return false;
        }
        // The source is no longer an active tab; revoke any old agent grants.
        RevokeManual(tab);
        foreach(var key in crossGrants.Where(p=>p.Value.Tab==tab.Id).Select(p=>p.Key).ToArray())crossGrants.Remove(key);
        foreach(var key in agentSelections.Where(p=>p.Value==tab.Id).Select(p=>p.Key).ToArray())agentSelections.Remove(key);
        agentBridgeOpened.Remove(tab.Id);
        agentQueues.Remove(oldKey);
        try{if(tab.View!=null)tab.View.Dispose();}catch{}
        display.Children.Remove(tab.Frame);
        groupExpansion[target.Id]=true;
        HideMoveTargets();
        if(!background)ShowPublicAgentTab(moved);else{agentBridgeOpened.Add(moved.Id);AgentTabVisibility(moved,false);RefreshWorkspacePicker();}
        // Visible controller initializes with destination profile; no OS focus steal.
        var open=RunUiWork(()=>EnsurePublicTab(moved));
        if(moveConfirmation!=null)moveConfirmation.Text="Вкладка перенесена в «"+target.Label+"». Авторизация исходной группы не переносится.";
        OwnerDiagnostic("move_complete_no_grant");
        return true;
    }

    private void RevokeManual(PublicAgentTab tab)
    {
        RevokeLocalGrant(tab);
        tab.GrantedActor=null;tab.GrantedUrl=null;tab.GrantedEpoch=-1;
    }

    // Close precisely the owner tab represented by this group row; do not select or
    // replace another group's current tab, and keep the same persistent profile.
    private bool OwnerTabStillPresent(PublicAgentTab tab)
    {
        PublicAgentTab current;
        return tab!=null&&publicAgentTabs.TryGetValue(tab.Key,out current)&&ReferenceEquals(tab,current);
    }
    private void CloseOwnerTabFromList(PublicAgentTab tab,bool byAgent=false)
    {
        if((!byAgent&&!OwnerUiAllowed())||tab==null)return;
        PublicAgentTab actual;AgentWorkspace w;
        if(!publicAgentTabs.TryGetValue(tab.Key,out actual)||!Object.ReferenceEquals(actual,tab)||
           !agentWorkspaces.TryGetValue(tab.Workspace,out w)||w.Closed||w.Busy||
           !tab.Manual||!tab.OwnerPersistent){
            if(ownerAddressStatus!=null)ownerAddressStatus.Text="\u0412\u043a\u043b\u0430\u0434\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u0430 \u0434\u043b\u044f \u0437\u0430\u043a\u0440\u044b\u0442\u0438\u044f.";
            return;
        }
        if(tab.PopupPending||
           agentRunning.Contains(tab.Key)||agentQuarantined.Contains(tab.Key)||
           (agentQueues.ContainsKey(tab.Key)&&agentQueues[tab.Key].Count!=0)){
            if(ownerAddressStatus!=null)ownerAddressStatus.Text="\u0412\u043a\u043b\u0430\u0434\u043a\u0430 \u0437\u0430\u043d\u044f\u0442\u0430, \u043f\u043e\u0432\u0442\u043e\u0440\u0438\u0442\u0435 \u043f\u043e\u0441\u043b\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043d\u0438\u044f.";
            return;
        }
        if(Object.ReferenceEquals(armedDragTab,tab)||Object.ReferenceEquals(draggedTab,tab))
            CancelOwnerDrag(null);
        bool selected=w.SelectedId==tab.Id;
        bool activeGroup=activeWorkspace==w.Id;
        string previousSelection=w.SelectedId;
        RevokeManual(tab);
        publicAgentTabs.Remove(tab.Key);
        if(selected)
            w.SelectedId=publicAgentTabs.Values.Where(t=>t.Workspace==w.Id).Select(t=>t.Id).FirstOrDefault();
        try{SaveWorkspaceTabs();}
        catch{
            publicAgentTabs.Add(tab.Key,tab);
            w.SelectedId=previousSelection;
            if(ownerAddressStatus!=null)ownerAddressStatus.Text="\u041d\u0435 \u0443\u0434\u0430\u043b\u043e\u0441\u044c \u0441\u043e\u0445\u0440\u0430\u043d\u0438\u0442\u044c \u0437\u0430\u043a\u0440\u044b\u0442\u0438\u0435 \u0432\u043a\u043b\u0430\u0434\u043a\u0438.";
            return;
        }
        temporary4.Remove(tab.Id);agentBridgeOpened.Remove(tab.Id);agentBridgeObserved.Remove(tab.Id);
        if(!byAgent)Remember58(tab);
        foreach(var key in crossGrants.Where(p=>p.Value.Tab==tab.Id).Select(p=>p.Key).ToArray())
            crossGrants.Remove(key);
        foreach(var key in agentSelections.Where(p=>p.Value==tab.Id).Select(p=>p.Key).ToArray())
            agentSelections.Remove(key);
        agentQueues.Remove(tab.Key);
        try{if(tab.View!=null)tab.View.Dispose();}catch{}
        display.Children.Remove(tab.Frame);
        if(activeGroup&&selected)FocusWorkspace(w);
        else RefreshWorkspacePicker();
        if(ownerAddressStatus!=null)ownerAddressStatus.Text="\u0412\u043a\u043b\u0430\u0434\u043a\u0430 \u0437\u0430\u043a\u0440\u044b\u0442\u0430.";
    }


        // Поиск и восстановление адресов только в исходной группе
    readonly HashSet<string> pinned58=new HashSet<string>();
    readonly Stack<Tuple<string,string>> closed58=new Stack<Tuple<string,string>>();
    void Remember58(PublicAgentTab tab){
        Uri u;
        if(tab.OwnerPersistent&&OwnerUrl(tab.Url,out u))closed58.Push(Tuple.Create(tab.Workspace,u.AbsoluteUri));
        pinned58.Remove(tab.Id);
    }
    void Tabs58(){
        var w=new Window{Owner=window,Title="Вкладки · текущий сеанс",Width=680,Height=510};
        var dock=new DockPanel{Margin=new Thickness(10)};w.Content=dock;
        var q=new TextBox{Padding=new Thickness(6),ToolTip="Поиск по названию, группе или адресу"};
        DockPanel.SetDock(q,Dock.Top);dock.Children.Add(q);
        var undo=new NeonaButton617{Content="Открыть последний закрытый адрес в исходной группе",IsEnabled=closed58.Count>0,Margin=new Thickness(0,6,0,6)};
        DockPanel.SetDock(undo,Dock.Top);dock.Children.Add(undo);
        var list=new StackPanel();dock.Children.Add(new ScrollViewer{Content=list});
        Action refresh=null;refresh=()=>{
            list.Children.Clear();
            foreach(var t in publicAgentTabs.Values.OrderByDescending(x=>pinned58.Contains(x.Id)).ToList()){
                if(!agentWorkspaces.ContainsKey(t.Workspace)||t.PopupPending)continue;
                var txt=agentWorkspaces[t.Workspace].Label+" · "+t.OwnerTitle+" · "+t.Url;
                if(txt.IndexOf(q.Text,StringComparison.OrdinalIgnoreCase)<0)continue;
                var row=new DockPanel{Margin=new Thickness(0,3,0,0)};
                var pin=new NeonaButton617{Content=pinned58.Contains(t.Id)?"★":"☆",Width=34,ToolTip="Закрепить вверху списка до перезапуска"};
                pin.Click+=(a,b)=>{if(!pinned58.Add(t.Id))pinned58.Remove(t.Id);refresh();};
                row.Children.Add(pin);
                var go=new NeonaButton617{Content=new TextBlock{Text=txt,TextTrimming=TextTrimming.CharacterEllipsis},HorizontalContentAlignment=HorizontalAlignment.Left,Padding=new Thickness(6)};
                go.Click+=async (a,b)=>{if(OwnerUiAllowed()&&publicAgentTabs.ContainsKey(t.Key)){w.Close();await RunUiWork(()=>ActivatePublicTab(t));}};
                row.Children.Add(go);list.Children.Add(row);
            }
        };
        undo.Click+=async(a,b)=>{
            if(!OwnerUiAllowed()||closed58.Count==0)return;
            var pair=closed58.Peek();AgentWorkspace group;Uri u;
            if(MessengerBlocked672(pair.Item2)){undo.Content="Снимите галочку «Только блок мессенджеров»";return;}
            if(!agentWorkspaces.TryGetValue(pair.Item1,out group)||group.Closed||group.Busy||!OwnerUrl(pair.Item2,out u)||publicAgentTabs.Values.Count(x=>x.Manual)>=32){undo.Content="Группа недоступна или достигнут лимит вкладок";return;}
            var id=Guid.NewGuid().ToString("N");
            var child=new PublicAgentTab{Key=pair.Item1+"|manual|"+id,Id="ordinary:"+pair.Item1+":"+id,Workspace=pair.Item1,Url=u.AbsoluteUri,State="restored",Manual=true,OwnerPersistent=true,ManualProfile=OwnerGroupProfile(pair.Item1)};
            child.Frame=new Border{Child=Text("Восстановление",15,Brushes.Black),Visibility=Visibility.Collapsed};
            display.Children.Add(child.Frame);publicAgentTabs.Add(child.Key,child);
            w.Close();ShowPublicAgentTab(child);
            if(group.SelectedId!=child.Id){RemoveUncommittedChild(child);return;}
            closed58.Pop();await EnsurePublicTab(child);
        };
        q.TextChanged+=(a,b)=>refresh();refresh();w.Show();q.Focus();
    }
    private void CloseManualTab()
    {
        if(!OwnerUiAllowed())return;
        var t=SelectedManualTab();
        if(t==null)return;
        if(t.State=="loading"||agentRunning.Contains(t.Key)||agentQuarantined.Contains(t.Key)){
            ownerAddressStatus.Text="Вкладка занята.";return;
        }
        RevokeManual(t);publicAgentTabs.Remove(t.Key);
        var w=agentWorkspaces[t.Workspace];var previous=w.SelectedId;
        w.SelectedId=publicAgentTabs.Values.Where(x=>x.Workspace==w.Id).Select(x=>x.Id).FirstOrDefault();
        try{SaveWorkspaceTabs();}catch{publicAgentTabs.Add(t.Key,t);w.SelectedId=previous;OwnerDiagnostic("close_save_failed");return;}
        Remember58(t);
        if(t.View!=null)t.View.Dispose();
        display.Children.Remove(t.Frame);
        FocusWorkspace(w);ownerAddressStatus.Text="Ручная вкладка закрыта.";
    }

    private static string AddressGroup681(string active,bool exists){return exists&&!String.IsNullOrEmpty(active)?active:OwnerWorkspace;}
    private string NewAddressPrompt681(AgentWorkspace w){
        var box=new Window{Owner=window,Title="Новая вкладка",Width=500,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
        var p=new StackPanel{Margin=new Thickness(15)};
        p.Children.Add(new TextBlock{Text="Открыть адрес в группе «"+w.Label+"»",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)});
        var address=new TextBox{MaxLength=16384,Padding=new Thickness(6),Margin=new Thickness(0,0,0,8)};p.Children.Add(address);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var open=new Button{Content="Открыть",IsDefault=true,MinWidth=88,Margin=new Thickness(0,0,6,0)};
        var cancel=new Button{Content="Отмена",IsCancel=true,MinWidth=88};
        actions.Children.Add(open);actions.Children.Add(cancel);p.Children.Add(actions);
        open.Click+=(o,e)=>{Uri u;if(OwnerUrl(address.Text,out u)){box.DialogResult=true;}};
        box.Loaded+=(o,e)=>address.Focus();box.Content=p;
        return box.ShowDialog()==true?address.Text:null;
    }

    private async Task OwnerAddressAction(bool forceNew)
    {
        if(!OwnerUiAllowed())return;
        Uri uri;AgentWorkspace w;
        string target=AddressGroup681(activeWorkspace,agentWorkspaces.ContainsKey(activeWorkspace??""));
        if(stopping||!workspaceTabsReady||sharedEnvironment==null||!agentWorkspaces.TryGetValue(target,out w)||w.Busy||w.Closed){ownerAddressStatus.Text="Выбранная группа недоступна.";return;}
        var current=SelectedManualTab();
        string address=ownerAddress.Text;
        if(forceNew&&(String.IsNullOrWhiteSpace(address)||(current!=null&&current.Workspace==w.Id&&String.Equals(address,current.Url,StringComparison.Ordinal)))){
            address=NewAddressPrompt681(w);
            if(address==null)return;
            if(!OwnerUiAllowed()||w.Busy||w.Closed||AddressGroup681(activeWorkspace,agentWorkspaces.ContainsKey(activeWorkspace??""))!=target)return;
        }
        if(!OwnerUrl(address,out uri)){ownerAddressStatus.Text="Адрес не разрешён.";return;}
        string url=uri.AbsoluteUri;
        if(MessengerBlocked672(url)){ownerAddressStatus.Text=MessengerOnlyMessage672;return;}
        var active=forceNew||current==null||current.Workspace!=w.Id?null:current;
        var existing=publicAgentTabs.Values.FirstOrDefault(t=>t.Manual&&t.Workspace==w.Id&&t.Url==url);
        if(existing!=null&&existing!=active){ShowPublicAgentTab(existing);await EnsurePublicTab(existing);return;}
        if(active!=null){
            if(active.State=="loading"||agentRunning.Contains(active.Key)||agentQuarantined.Contains(active.Key)){
                ownerAddressStatus.Text="Вкладка занята, повторите после завершения.";return;
            }
            if(active.Url==url){ownerAddressStatus.Text="Адрес уже открыт.";return;}
            if(active.View==null||active.View.CoreWebView2==null){ownerAddressStatus.Text="Вкладка не готова.";return;}
            RevokeManual(active);active.State="loading";
            active.View.CoreWebView2.Navigate(url);
            ownerAddressStatus.Text="Переход: прежний доступ отозван.";return;
        }
        if(publicAgentTabs.Values.Count(t=>t.Manual)>=32){ownerAddressStatus.Text="Достигнут предел ручных вкладок.";return;}
        var key=Guid.NewGuid().ToString("N");
        active=new PublicAgentTab{Key=w.Id+"|manual|"+key,Id="ordinary:"+w.Id+":"+key,
            Workspace=w.Id,Url=url,State="restored",Manual=true,OwnerPersistent=!agentParallelTest,ManualProfile=!agentParallelTest?OwnerGroupProfile(w.Id):"neona-manual-"+key};
        active.Frame=new Border{Child=Text("Открытие ручной вкладки",15,Brushes.Black),Visibility=Visibility.Collapsed};
        display.Children.Add(active.Frame);publicAgentTabs.Add(active.Key,active);
        ShowPublicAgentTab(active);await EnsurePublicTab(active);
        ownerAddressStatus.Text="Вкладка открыта в группе «"+w.Label+"».";
    }

    private async Task OwnerGrantRead()
    {
        if(!OwnerUiAllowed())return;
        var tab=SelectedManualTab();AgentWorkspace target;
        var id=ownerHandoffTarget.SelectedValue as string;
        if(!brokerBound||tab==null||tab.OwnerPersistent||tab.Workspace!=OwnerWorkspace||id==null||!agentWorkspaces.TryGetValue(id,out target)||
           id==OwnerWorkspace||!target.Operations.Contains("read")||tab.State!="loaded"||
           tab.View==null||tab.View.CoreWebView2==null||agentRunning.Contains(tab.Key)||agentQuarantined.Contains(tab.Key)){
            ownerAddressStatus.Text="Выберите готовую ручную вкладку и рабочий чат.";return;
        }
        var core=tab.View.CoreWebView2;long epoch=tab.NavigationEpoch;string url=core.Source;
        string safe;
        try{
            var check=core.ExecuteScriptAsync("(()=>!document.querySelector('input,textarea,select,[contenteditable=true],form,iframe,frame'))()");
            if(await Task.WhenAny(check,Task.Delay(3000))!=check){agentQuarantined.Add(tab.Key);ownerAddressStatus.Text="Проверка страницы не завершена.";return;}
            safe=await check;
        }catch{ownerAddressStatus.Text="Страница не проверена.";return;}
        if(stopping||safe!="true"||tab.NavigationEpoch!=epoch||core.Source!=url||tab.Url!=url||tab.State!="loaded"||
           SelectedManualTab()!=tab||(ownerHandoffTarget.SelectedValue as string)!=id){
            ownerAddressStatus.Text="Передача отклонена: страница или цель изменилась, либо есть поля ввода.";return;
        }
        tab.GrantedActor=id;tab.GrantedUrl=url;tab.GrantedEpoch=epoch;
        ownerAddressStatus.Text="Чтение передано выбранному чату до следующей навигации.";
    }

    private bool ManualAllowed(PublicAgentTab t,string actor,long epoch)
    {
        return t!=null&&t.Manual&&!t.OwnerPersistent&&t.State=="loaded"&&t.GrantedActor==actor&&t.GrantedEpoch==epoch&&
            t.NavigationEpoch==epoch&&t.GrantedUrl==t.Url&&t.View!=null&&t.View.CoreWebView2!=null&&
            t.View.CoreWebView2.Source==t.GrantedUrl&&t.View.CoreWebView2.Profile.ProfileName==t.ManualProfile&&
            t.View.CoreWebView2.Profile.IsInPrivateModeEnabled;
    }

    private async Task<PublicAgentTab> OpenPublicAgentTab(string url,string workspace)
    {
        AgentWorkspace w;
        if(stopping||sharedEnvironment==null||!workspaceTabsReady||!AgentRouteAllowed(url)||
           !agentWorkspaces.TryGetValue(workspace,out w)||w.Closed)return null;
        url=new Uri(url).AbsoluteUri;
        string key=AgentTabKey(url,workspace);
        PublicAgentTab active;
        if(!publicAgentTabs.TryGetValue(key,out active)){
            var prior=w.SelectedId;
            active=DescribePublicTab(url,w);
            try{SaveWorkspaceTabs();}
            catch{publicAgentTabs.Remove(key);display.Children.Remove(active.Frame);w.SelectedId=prior;return null;}
        }
        if(activeWorkspace==workspace)RefreshWorkspacePicker();
        await EnsurePublicTab(active);
        return active;
    }

    private Task EnsurePublicTab(PublicAgentTab active)
    {
        if(MessengerTabBlocked672(active))return Task.FromResult(false);
        if(active.Initialization!=null)return active.Initialization;
        if(stopping||active.State!="restored")return Task.FromResult(false);
        active.State="loading";
        TracePhase("webview_construct_begin");
        active.View=new WebView2();
        active.Frame.Child=active.View;
        TracePhase("webview_construct_end");
        active.Initialization=InitializePublicTab(active);
        return active.Initialization;
    }

    private bool AllowedLinkUrl(string raw,out Uri uri)
    {
        uri=null;Uri parsed;
        if(!OwnerUrl(raw,out parsed)||!Uri.TryCreate(raw,UriKind.Absolute,out uri))return false;
        if(parsed.Scheme!="https"&&!((linkUiTest||ownerAcceptance)&&parsed.Scheme=="http"&&parsed.Host=="127.0.0.1"&&parsed.Port==new Uri(baseUrl).Port)){uri=null;return false;}
        uri=parsed;return true;
    }

    private bool LinkSourceCurrent(PublicAgentTab tab)
    {
        AgentWorkspace w;PublicAgentTab current;
        return !stopping&&CanOwnerMove(tab)&&publicAgentTabs.TryGetValue(tab.Key,out current)&&ReferenceEquals(tab,current)&&
            agentWorkspaces.TryGetValue(tab.Workspace,out w)&&!w.Busy&&!w.Closed&&SelectedOrdinaryTab()==tab;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hwnd,uint flags);
    private bool OwnerForeground()
    {
        if(readonlyConnector||agentParallelTest||stopping)return false;
        var own=new System.Windows.Interop.WindowInteropHelper(window).Handle;
        var foreground=GetForegroundWindow();
        return own!=IntPtr.Zero&&foreground!=IntPtr.Zero&&
            (foreground==own||GetAncestor(foreground,3)==own);
    }
    private bool OwnerLinkSurface(PublicAgentTab tab)
    {
        return OwnerForeground()&&tab!=null&&tab.OwnerPersistent&&LinkSourceCurrent(tab);
    }

    private async void OnOrdinaryNewWindow(PublicAgentTab opener,CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled=true;
        if(MessengerBlocked672(e.Uri)){if(ownerAddressStatus!=null)ownerAddressStatus.Text=MessengerOnlyMessage672;OwnerDiagnostic("ordinary_messenger_only");return;}
        bool agent=AgentWindow5(opener)&&opener.OwnerPersistent&&opener.Workspace!=OwnerWorkspace&&OwnerTabStillPresent(opener);
        if(!agent&&!e.IsUserInitiated){OwnerDiagnostic("popup_no_user_gesture");return;}
        if(!agent&&!OwnerForeground()){OwnerDiagnostic("popup_not_owner_foreground");return;}
        if((!agent&&!OwnerLinkSurface(opener)||agent&&!OwnerTabStillPresent(opener))){OwnerDiagnostic("popup_source_not_selected_or_ready");return;}
        Uri uri;bool blank=String.IsNullOrEmpty(e.Uri)||e.Uri=="about:blank";
        if(!blank&&!AllowedLinkUrl(e.Uri,out uri)){OwnerDiagnostic("popup_scheme_denied");return;}
        if(!blank&&e.IsUserInitiated&&OwnerLinkSurface(opener)&&IgLink629(opener.View.CoreWebView2.Source,e.Uri)){Link623(e.Uri,true);return;}
if(publicAgentTabs.Values.Count(t=>t.Manual)>=32||!linkOpening.Add(opener.Id)){OwnerDiagnostic("popup_limit_or_busy");return;}
        var deferral=e.GetDeferral();
        string group=opener.Workspace;long epoch=opener.NavigationEpoch;
        PublicAgentTab child=null;
        try{
            await RunUiWork(async ()=>{
                if((!agent&&!OwnerLinkSurface(opener)||agent&&!OwnerTabStillPresent(opener))){OwnerDiagnostic("popup_owner_changed");return;}
                child=CreateOwnerChild(opener,blank?"about:blank":e.Uri,true);
                if(child==null){OwnerDiagnostic("popup_create_failed");return;}
                // NewWindow must receive an initialized, never navigated view
                // in the same environment/profile, before completing deferral.
                await EnsurePublicTab(child);
                if(stopping||child.State=="failed"||child.View.CoreWebView2==null||
                    opener.Workspace!=group||opener.NavigationEpoch!=epoch||(!agent&&!OwnerLinkSurface(opener)||agent&&!OwnerTabStillPresent(opener))){
                    OwnerDiagnostic("popup_source_changed");return;
                }
                e.NewWindow=child.View.CoreWebView2;
                e.Handled=false;
                child.PopupPending=false;
                if(agent){opened5[opener.Id]=child.Id;temporary4.Add(child.Id);agentBridgeOpened.Add(child.Id);AgentTabVisibility(child,false);RefreshWorkspacePicker();}else if(SelectedOrdinaryTab()==opener)ShowPublicAgentTab(child);else RefreshWorkspacePicker();
                OwnerDiagnostic("popup_attached");
                if(blank)ScheduleBlankExpiry(child);
                else SchedulePopupExpiry(child);
            });
        }catch{OwnerDiagnostic("popup_attach_failed");}
        finally{
            try{if(child!=null&&child.PopupPending)RemoveUncommittedChild(child);}
            finally{linkOpening.Remove(opener.Id);deferral.Complete();}
        }
    }

    private PublicAgentTab CreateOwnerChild(PublicAgentTab opener,string url,bool pending)
    {
        if(MessengerBlocked672(url)||!opener.OwnerPersistent||(!LinkSourceCurrent(opener)&&!(AgentWindow5(opener)&&OwnerTabStillPresent(opener)))||publicAgentTabs.Values.Count(t=>t.Manual)>=32)return null;
        string group=opener.Workspace,id=Guid.NewGuid().ToString("N");
        var child=new PublicAgentTab{Key=group+"|manual|"+id,Id="ordinary:"+group+":"+id,Workspace=group,
            Url=url,State="restored",Manual=true,OwnerPersistent=true,LinkChild=true,PopupPending=pending,
            PopupBlankAllowed=pending&&url=="about:blank",PopupDeadline=DateTime.UtcNow.AddSeconds(15),ManualProfile=OwnerGroupProfile(group)};
        child.Frame=new Border{Child=Text("Открытие ссылки",15,Brushes.Black),Visibility=Visibility.Collapsed};
        display.Children.Add(child.Frame);publicAgentTabs.Add(child.Key,child);return child;
    }

    private void RemoveUncommittedChild(PublicAgentTab child)
    {
        if(stopping)return;
        publicAgentTabs.Remove(child.Key);
        if(child.View!=null)child.View.Dispose();
        display.Children.Remove(child.Frame);
        var w=agentWorkspaces[child.Workspace];
        if(w.SelectedId==child.Id){
            w.SelectedId=publicAgentTabs.Values.Where(t=>t.Workspace==w.Id).Select(t=>t.Id).FirstOrDefault();
            if(activeWorkspace==w.Id)FocusWorkspace(w);
        }
        try{SaveWorkspaceTabs();}catch{OwnerDiagnostic("popup_cleanup_save_failed");}
        RefreshWorkspacePicker();
    }
    private async void ScheduleBlankExpiry(PublicAgentTab child)
    {
        await Task.Delay(15000);
        if(!stopping&&publicAgentTabs.ContainsKey(child.Key)&&child.PopupBlankAllowed){
            OwnerDiagnostic("popup_blank_expired");RemoveUncommittedChild(child);
        }
    }
    private async void SchedulePopupExpiry(PublicAgentTab child)
    {
        await Task.Delay(15000);
        if(!stopping&&publicAgentTabs.ContainsKey(child.Key)&&child.State=="loading"){
            OwnerDiagnostic("popup_navigation_timeout");
            // Do not dispose a view with active native navigation; owner can close it.
            child.View.CoreWebView2.Stop();child.State="failed";RefreshNavigationButtons();
        }
    }

    private async Task<PublicAgentTab> OpenOwnerLinkTab(PublicAgentTab opener,Uri uri,string group,long epoch)
    {
        Uri checkedUri;
        if(!OwnerLinkSurface(opener)||opener.Workspace!=group||opener.NavigationEpoch!=epoch||
            !AllowedLinkUrl(uri.AbsoluteUri,out checkedUri))return null;
        return await OpenOwnerLinkCore(opener,checkedUri);
    }
    private async Task<PublicAgentTab> OpenOwnerLinkCore(PublicAgentTab opener,Uri uri)
    {
        Uri checkedUri;
        if(!LinkSourceCurrent(opener)||!AllowedLinkUrl(uri.AbsoluteUri,out checkedUri))return null;
        var child=CreateOwnerChild(opener,checkedUri.AbsoluteUri,false);
        if(child==null)return null;
        ShowPublicAgentTab(child);
        await EnsurePublicTab(child);
        if(stopping||child.State=="failed"){if(!stopping)RemoveUncommittedChild(child);return null;}
        return child;
    }

    private CoreWebView2ContextMenuItem[] BuildLinkMenu(CoreWebView2Environment environment)
    {
        return new[]{
            environment.CreateContextMenuItem("Открыть ссылку в новой вкладке",null,CoreWebView2ContextMenuItemKind.Command),
            environment.CreateContextMenuItem("Копировать ссылку",null,CoreWebView2ContextMenuItemKind.Command)
        };
    }

    // ─────────────── Правая кнопка и сохранение изображений ───────────────
    // Keep the native image/text/page menu, including WebView2 Save Image As.
    // Custom link actions remain scoped to the owner's currently selected tab.

    private static string SafeDownloadName(string candidate,string fallbackExtension)
    {
        string name=String.IsNullOrWhiteSpace(candidate)?"resource":candidate.Trim();
        foreach(char c in Path.GetInvalidFileNameChars())name=name.Replace(c,'_');
        if(name.Length>120)name=name.Substring(0,120);
        if(String.IsNullOrWhiteSpace(Path.GetExtension(name))&&!String.IsNullOrWhiteSpace(fallbackExtension))
            name+=fallbackExtension.StartsWith(".")?fallbackExtension:"."+fallbackExtension;
        return name;
    }

    private async Task<byte[]> ImageBytes60(CoreWebView2 core,string capturedSource,System.Drawing.Point location,double zoom)
    {


        string source=capturedSource??"";
        string mime="",dataBase64="",suggested="resource";
        try{
            if(!String.IsNullOrWhiteSpace(source)){
                var u=new Uri(source,UriKind.Absolute);
                string leaf=Uri.UnescapeDataString(Path.GetFileName(u.AbsolutePath));
                if(!String.IsNullOrWhiteSpace(leaf))suggested=leaf;
            }
        }catch{}
        // Берём уже загруженное изображение из текущей страницы, без повторного запроса.
        if(source.StartsWith("https://",StringComparison.OrdinalIgnoreCase)){
            try{
                await core.CallDevToolsProtocolMethodAsync("Page.enable","{}");
                var tree=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=16777216}.Deserialize<Dictionary<string,object>>(await core.CallDevToolsProtocolMethodAsync("Page.getResourceTree","{}"));
                var frame=(Dictionary<string,object>)tree["frameTree"];
                var meta=(Dictionary<string,object>)frame["frame"];
                foreach(var resource in (System.Collections.IEnumerable)frame["resources"]){
                    var item=resource as Dictionary<string,object>;
                    if(item==null||AgentString(item,"url")!=source||AgentString(item,"type")!="Image")continue;
                    mime=AgentString(item,"mimeType")??"";
                    if(!mime.StartsWith("image/",StringComparison.OrdinalIgnoreCase))break;
                    string payload=await core.CallDevToolsProtocolMethodAsync("Page.getResourceContent",json.Serialize(new {frameId=meta["id"],url=source}));
                    var reader=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=67108864};
                    var content=reader.Deserialize<Dictionary<string,object>>(payload);
                    if((bool)content["base64Encoded"])dataBase64=AgentString(content,"content");
                    break;
                }
            }catch{}
        }
        if(source.StartsWith("data:",StringComparison.OrdinalIgnoreCase)){
            int comma=source.IndexOf(',');
            if(comma>5){
                string head=source.Substring(5,comma-5);mime=head.Split(';')[0];
                if(head.IndexOf(";base64",StringComparison.OrdinalIgnoreCase)>=0)dataBase64=source.Substring(comma+1);
            }
        }
        if(String.IsNullOrEmpty(dataBase64)&&(source.StartsWith("blob:",StringComparison.OrdinalIgnoreCase)||source.StartsWith("https://",StringComparison.OrdinalIgnoreCase))){
            string js="(async()=>{try{const r=await fetch("+json.Serialize(source)+");if(!r.ok)return null;const b=await r.blob();if(!b.type.startsWith('image/'))return null;return await new Promise((ok,no)=>{const fr=new FileReader();fr.onload=()=>ok({mime:b.type,data:String(fr.result).split(',')[1]||'',name:'resource'});fr.onerror=no;fr.readAsDataURL(b);});}catch(e){return null;}})()";
            var reader60=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=67108864};
            var reply60=reader60.Deserialize<Dictionary<string,object>>(await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new{expression=js,awaitPromise=true,returnByValue=true})));
            var result60=(Dictionary<string,object>)reply60["result"];
            var obj=result60.ContainsKey("value")?result60["value"] as Dictionary<string,object>:null;
            if(obj!=null){mime=Convert.ToString(obj.ContainsKey("mime")?obj["mime"]:"");dataBase64=Convert.ToString(obj.ContainsKey("data")?obj["data"]:"");}
        }
        if(String.IsNullOrEmpty(dataBase64)&&String.IsNullOrEmpty(source)){
            double scale=zoom<=0?1.0:zoom;
            double x=location.X/scale,y=location.Y/scale;
            string js="(async()=>{try{let n=document.elementFromPoint("+x.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+y.ToString(System.Globalization.CultureInfo.InvariantCulture)+");if(!n)return null;let el=n;for(let i=0;i<6&&el;i++,el=el.parentElement){let src='';if(el.tagName==='IMG')src=el.currentSrc||el.src||'';else if(el.tagName==='VIDEO')src=el.currentSrc||el.poster||el.src||'';if(!src){const bg=getComputedStyle(el).backgroundImage||'';const m=bg.match(/^url\\([\"']?(.*?)[\"']?\\)$/);if(m)src=m[1];}if(src){try{const u=new URL(src,document.baseURI).href;const r=await fetch(u,{credentials:'include'});const b=await r.blob();const data=await new Promise((ok,no)=>{const fr=new FileReader();fr.onload=()=>ok(String(fr.result).split(',')[1]||'');fr.onerror=no;fr.readAsDataURL(b);});return {mime:b.type||'',data:data,name:(new URL(u)).pathname.split('/').pop()||'resource'};}catch(e){}}if(el.tagName==='CANVAS'){try{const d=el.toDataURL('image/png');return {mime:'image/png',data:d.split(',')[1]||'',name:'canvas.png'};}catch(e){}}}let r=n.getBoundingClientRect();if(r.width<2||r.height<2)return null;const c=document.createElement('canvas');c.width=Math.max(1,Math.round(r.width*devicePixelRatio));c.height=Math.max(1,Math.round(r.height*devicePixelRatio));return null;}catch(e){return null;}})()";
            var reader60=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=67108864};
            var reply60=reader60.Deserialize<Dictionary<string,object>>(await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new{expression=js,awaitPromise=true,returnByValue=true})));
            var result60=(Dictionary<string,object>)reply60["result"];
            var obj=result60.ContainsKey("value")?result60["value"] as Dictionary<string,object>:null;
            if(obj!=null){
                mime=Convert.ToString(obj.ContainsKey("mime")?obj["mime"]:"");
                dataBase64=Convert.ToString(obj.ContainsKey("data")?obj["data"]:"");
                string n=Convert.ToString(obj.ContainsKey("name")?obj["name"]:"");
                if(!String.IsNullOrWhiteSpace(n))suggested=n;
            }
        }
        if(String.IsNullOrWhiteSpace(dataBase64))throw new IOException("Сайт не передал данные изображения.");
        return Convert.FromBase64String(dataBase64);
    }
    // Формат определяется по содержимому. У Авито URL может заканчиваться произвольным идентификатором.
    private string Format60(byte[] b){
        if(b.Length<16)throw new IOException("Пустое или повреждённое изображение.");
        string head=Encoding.ASCII.GetString(b,0,12);
        if(head.StartsWith("RIFF")&&head.Substring(8)=="WEBP"&&BitConverter.ToUInt32(b,4)+8L==b.Length)return ".webp";
        if(b[0]==255&&b[1]==216&&b[2]==255)return ".jpg";
        if(b[0]==137&&head.Substring(1,3)=="PNG")return ".png";
        if(head.StartsWith("GIF87a")||head.StartsWith("GIF89a"))return ".gif";
        if(head.StartsWith("BM")&&BitConverter.ToUInt32(b,2)==b.Length)return ".bmp";
        if(head.Substring(4)=="ftypavif"||head.Substring(4)=="ftypavis")return ".avif";
        throw new IOException("Не удалось подтвердить формат изображения.");
    }
    private void WriteImage60(string path,byte[] bytes,bool overwrite){
        var tmp=Path.Combine(Path.GetDirectoryName(path),".neona-"+Guid.NewGuid().ToString("N")+".part");
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
            if(!File.ReadAllBytes(tmp).SequenceEqual(bytes))throw new IOException("Ошибка проверки записи.");
            if(overwrite)File.Replace(tmp,path,null);else File.Move(tmp,path);
            if(!File.ReadAllBytes(path).SequenceEqual(bytes))throw new IOException("Итоговый файл не прошёл проверку.");
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    private async Task SaveOwnerContextResource(PublicAgentTab tab,string source,System.Drawing.Point point){
        if(!OwnerTabStillPresent(tab)||SelectedOrdinaryTab()!=tab||tab.View==null)return;
        long epoch=tab.NavigationEpoch;
        try{
            var b=await ImageBytes60(tab.View.CoreWebView2,source,point,tab.View.ZoomFactor);
            string ext=Format60(b);
            if(!OwnerTabStillPresent(tab)||SelectedOrdinaryTab()!=tab||tab.NavigationEpoch!=epoch)return;
            string name="image-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+ext;
            Uri u;
            if(Uri.TryCreate(source,UriKind.Absolute,out u)&&u.Scheme=="https"){
                if(u.Host.EndsWith(".avito.st",StringComparison.OrdinalIgnoreCase))name="Avito-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+ext;
                else if(Path.GetExtension(u.AbsolutePath).ToLowerInvariant()==ext)name=SafeDownloadName(Path.GetFileNameWithoutExtension(u.AbsolutePath),"")+ext;
            }
            var dlg=new SaveFileDialog{Title="Сохранить изображение",FileName=name,Filter="Изображение "+ext+"|*"+ext,DefaultExt=ext,OverwritePrompt=true,AddExtension=true,InitialDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")};
            if(dlg.ShowDialog(window)!=true)return;
            if(!String.Equals(Path.GetExtension(dlg.FileName),ext,StringComparison.OrdinalIgnoreCase))throw new IOException("Для этого изображения нужно расширение "+ext);
            WriteImage60(dlg.FileName,b,File.Exists(dlg.FileName));
            jobs5.Add(new Job5{id=Guid.NewGuid().ToString("N"),tab=tab.Id,group=tab.Workspace,name=Path.GetFileName(dlg.FileName),path=dlg.FileName,state="completed",bytes=b.Length,total=b.Length});
            ownerAddressStatus.Text="Сохранено: "+dlg.FileName+" · "+b.Length+" Б";
        }catch(Exception ex){ownerAddressStatus.Text="Не удалось сохранить изображение: "+ex.Message;}
    }

    // ПКМ: штатные команды WebView2 сохраняются, ссылка и фото независимы.
    private async Task<string> Eval61(CoreWebView2 core,string method,object args,string field){
        var r=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=4194304}.Deserialize<Dictionary<string,object>>(await core.CallDevToolsProtocolMethodAsync("Runtime."+method,json.Serialize(args)));
        if(r.ContainsKey("exceptionDetails")||!r.ContainsKey("result"))throw new IOException("Плеер не передал видео. Включите воспроизведение и повторите. Запись недоступна для защищённых потоков, прямого эфира и остатка более часа.");
        return AgentString((Dictionary<string,object>)r["result"],field);
    }
    // Загрузка целого ролика по ссылке. Адрес всегда подтверждает владелец.
    private string Link63(string raw){
        Uri u;
        if(!Uri.TryCreate(raw,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo.Length!=0)return "";
        string h=u.IdnHost.ToLowerInvariant();
        if(ServiceDomain(h,"vk.com")||ServiceDomain(h,"vk.ru")||ServiceDomain(h,"vkvideo.ru")){
            var m=System.Text.RegularExpressions.Regex.Match(Uri.UnescapeDataString(u.PathAndQuery),@"(?:/|=)(video|clip)(-?[0-9]+_[0-9]+)");
            if(m.Success)return "https://vkvideo.ru/"+m.Groups[1].Value+m.Groups[2].Value;
        }
        if(ServiceDomain(h,"ok.ru")){
            var m=System.Text.RegularExpressions.Regex.Match(u.AbsolutePath,@"^/(?:video|videoembed)/([0-9]+)");
            if(m.Success)return "https://ok.ru/video/"+m.Groups[1].Value;
        }
        return "";
    }
    private async void Download63(string url){
        string folder=null;
        System.Diagnostics.Process proc=null;
        bool cancel=false;
        Window box=null;
        try{
            var input=new TextBox{Text=url,Margin=new Thickness(5),Padding=new Thickness(5)};
            var panel=new StackPanel{Margin=new Thickness(10)};
            var status63=new TextBlock{Text="Ссылка на конкретное видео ВК или Одноклассников",Margin=new Thickness(5),TextWrapping=TextWrapping.Wrap};
            var start=new NeonaButton617{Content="Скачать целиком",Padding=new Thickness(5),Margin=new Thickness(5),IsDefault=true};
            var paste=new NeonaButton617{Content="Вставить ссылку",Margin=new Thickness(5)};
            panel.Children.Add(status63);panel.Children.Add(input);panel.Children.Add(paste);panel.Children.Add(start);
            box=new Window{Owner=window,Title="Neona · Видео по ссылке",Width=540,SizeToContent=SizeToContent.Height,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            paste.Click+=(o,e)=>{try{input.Text=Clipboard.GetText().Trim();}catch{status63.Text="Не удалось прочитать буфер. Вставьте ссылку вручную.";}};
            start.Click+=(o,e)=>{url=Link63(input.Text.Trim());if(url==""){status63.Text="Откройте само видео и скопируйте его ссылку из меню «Поделиться».";return;}box.DialogResult=true;};
            if(box.ShowDialog()!=true)return;
            folder=Path.Combine(Path.GetTempPath(),"NeonaVideo-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,"url.txt"),url);
            string script=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"video63.pyw");
            using(var sha=System.Security.Cryptography.SHA256.Create()){
                if(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(script))).Replace("-","").ToLowerInvariant()!="f68a3c0ebe0ef2e8a42f59926a314a127c330fd7e864c3586cd2e1f9203587e7")throw new IOException("Изменён модуль загрузки видео.");
            }
            var psi=new System.Diagnostics.ProcessStartInfo(Bundle(@"runtime\pythonw.exe"),"-I \""+script+"\" \""+folder+"\""){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=folder};
            proc=System.Diagnostics.Process.Start(psi);
            var stat=new NeonaButton617{Content="Получаю видео… Нажмите для отмены",Padding=new Thickness(10)};
            box=new Window{Owner=window,Title="Neona · Загрузка видео",Width=400,Height=100,Content=stat,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            stat.Click+=(o,e)=>box.Close();
            box.Closed+=(o,e)=>{if(proc!=null&&!proc.HasExited){cancel=true;try{File.WriteAllText(Path.Combine(folder,"cancel"),"");}catch{}}};
            box.Show();
            string state=Path.Combine(folder,"state.json");
            while(!proc.HasExited){
                await Task.Delay(550);
                if(File.Exists(state))try{
                    var j=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(state));
                    if(j.ContainsKey("size"))stat.Content="Получено "+(Convert.ToInt64(j["size"])/1048576)+" МБ · нажмите для отмены";
                }catch{}
            }
            if(cancel)return;
            box.Close();
            if(proc.ExitCode!=0||!File.Exists(state))throw new IOException("Не удалось получить видео по ссылке. Проверьте, открывается ли ролик без входа.");
            var info=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(state));
            string name=AgentString(info,"name");
            if(!new[]{"media.mp4","media.webm","media.mkv"}.Contains(name))throw new IOException("Формат видео не подтверждён.");
            string file=Path.Combine(folder,name),ext=Path.GetExtension(name);
            long size=new FileInfo(file).Length;
            if(size<=0||size!=Convert.ToInt64(info["size"]))throw new IOException("Размер видео не совпадает.");
            var dlg=new SaveFileDialog{Title="Сохранить видео",FileName=url.Substring(url.LastIndexOf('/')+1)+ext,DefaultExt=ext,AddExtension=true,OverwritePrompt=true,Filter="Видео|*"+ext,InitialDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")};
            if(dlg.ShowDialog(window)!=true)return;
            var path=dlg.FileName;
            if(!String.Equals(Path.GetExtension(path),ext,StringComparison.OrdinalIgnoreCase))throw new IOException("Нужно расширение "+ext);
            var part=Path.Combine(Path.GetDirectoryName(path),".neona-"+Guid.NewGuid().ToString("N")+".part");
            bool overwrite=File.Exists(path);
            try{
                await Task.Run(()=>File.Copy(file,part,false));
                if(new FileInfo(part).Length!=size)throw new IOException("Ошибка записи.");
                if(overwrite)File.Replace(part,path,null);else File.Move(part,path);
            }finally{if(File.Exists(part))File.Delete(part);}
            if(new FileInfo(path).Length!=size)throw new IOException("Ошибка проверки видео.");
            jobs5.Add(new Job5{id=Guid.NewGuid().ToString("N"),tab="manual",group="",name=Path.GetFileName(path),path=path,state="completed",bytes=size,total=size});
            MessageBox.Show(window,"Видео сохранено · "+size+" Б\n"+path,"Neona");
        }catch(Exception ex){if(!stopping)MessageBox.Show(window,ex.Message,"Видео по ссылке");}
        finally{try{if(box!=null&&box.IsVisible)box.Close();if(folder!=null&&(proc==null||proc.HasExited))Directory.Delete(folder,true);}catch{}}
    }
    private string VideoLabel62(string src){
        return src!=null&&src.StartsWith("blob:")?"Записать видео с текущего места…":"Сохранить видео как…";
    }
    private readonly HashSet<CoreWebView2> busy62=new HashSet<CoreWebView2>();
    private async Task Video61(CoreWebView2 core,string src,Func<bool> current,string id,string group){
        string expression=@"(async()=>{const u="+json.Serialize(src)+@";
if(!/^(https:|blob:)/.test(u))throw Error();
const c=new AbortController(),timer=setTimeout(()=>c.abort(),600000);
const r=await fetch(u,{signal:c.signal});
if(!r.ok||r.status===206||!r.body)throw Error();
const rd=r.body.getReader();
let left=null;return {close(){clearTimeout(timer);c.abort()},async next(){
let chunks=[],size=0;
while(size<262144){let v=left;left=null;if(!v){const r=await rd.read();if(r.done)break;v=r.value}if(v.length>524288){left=v.subarray(524288);v=v.subarray(0,524288)}chunks.push(v);size+=v.length}
if(!size)return 'end';
return await new Promise((ok,no)=>{const f=new FileReader();f.onload=()=>ok(f.result.split(',')[1]);f.onerror=no;f.readAsDataURL(new Blob(chunks))})}}})()";
        bool recording=src.StartsWith("blob:");
        if(recording){
            if(System.Windows.MessageBox.Show(window,"Потоковое видео. Записать воспроизведение с текущего места до конца в WebM? Включите воспроизведение, не перематывайте и не закрывайте вкладку. Предел — час и 1 ГБ.","Запись видео",MessageBoxButton.YesNo)!=MessageBoxResult.Yes||!current())return;
            expression=@"(async()=>{const u="+json.Serialize(src)+@";const v=window.__neonaVideo62;
if(!v||v.mediaKeys||v.paused||!v.videoWidth||v.currentSrc!==u||!Number.isFinite(v.duration)||v.duration-v.currentTime>3600)throw Error();
const stream=v.captureStream();
if(!stream.getVideoTracks().length||stream.getTracks().some(t=>t.muted))throw Error();
const rec=new MediaRecorder(stream,{mimeType:'video/webm',videoBitsPerSecond:2400000});
let failed=false,total=0;
const stop=()=>{if(rec.state!=='inactive')rec.stop()};
const fail=()=>{failed=true;stop()};
const pause=()=>{if(!v.ended&&rec.state==='recording')rec.pause()};
const resume=()=>{if(rec.state==='paused')rec.resume()};
const events={ended:stop,error:fail,seeking:fail,pause,playing:resume,emptied:fail};
const timer=setTimeout(fail,3900000);
const cleanup=()=>{clearTimeout(timer);for(const [k,f] of Object.entries(events))v.removeEventListener(k,f);stream.getTracks().forEach(t=>t.stop())};
const body=new ReadableStream({start(ctrl){
for(const [k,f] of Object.entries(events))v.addEventListener(k,f);
rec.ondataavailable=e=>{if(e.data.size){total+=e.data.size;if(total>1073741824)fail();else ctrl.enqueue(e.data)}};
rec.onerror=fail;
rec.onstop=()=>{cleanup();if(failed)ctrl.error(Error());else ctrl.close()};
try{rec.start(750)}catch(e){cleanup();throw e}
}});
const rd=body.getReader();
let left=null;
return {finish(){stop()},close(){stop();cleanup()},async next(){let b=left;left=null;if(!b){const r=await rd.read();if(r.done)return 'end';b=r.value}
if(b.size>524288){left=b.slice(524288);b=b.slice(0,524288)}
return await new Promise((ok,no)=>{const f=new FileReader();f.onload=()=>ok(f.result.split(',').pop());f.onerror=no;f.readAsDataURL(b)})}}})()";
        }
        string oid=await Eval61(core,"evaluate",new{expression=expression,awaitPromise=true,returnByValue=false},"objectId");
        if(String.IsNullOrEmpty(oid))throw new IOException("Видео недоступно.");
        Window progress=null;bool closing=false;string tmp=null,path=null;bool overwrite=false;long size=0;
        try{
            Func<Task<string>> next=()=>Eval61(core,"callFunctionOn",new{objectId=oid,functionDeclaration="async function(){return await this.next()}",awaitPromise=true,returnByValue=true},"value");
            string chunk=await next();
            byte[] b=Convert.FromBase64String(chunk);
            string ext;
            if(b.Length>=32&&Encoding.ASCII.GetString(b,4,4)=="ftyp"&&Encoding.ASCII.GetString(b,8,4)!="avif"&&Encoding.ASCII.GetString(b,8,4)!="avis")ext=".mp4";
            else if(b.Length>=32&&b[0]==26&&b[1]==69&&b[2]==223&&b[3]==163&&Encoding.ASCII.GetString(b,0,Math.Min(256,b.Length)).Contains("webm"))ext=".webm";
            else throw new IOException("Нет целого файла MP4 или WebM. Возможно, видео передаётся потоком.");
            if(!current())return;
            var dlg=new SaveFileDialog{Title="Сохранить видео",FileName="video-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+ext,Filter="Видео|*"+ext,DefaultExt=ext,OverwritePrompt=true,AddExtension=true,InitialDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")};
            if(dlg.ShowDialog(window)!=true||!current())return;
            if(recording){
                var finish=new NeonaButton617{Content="Остановить и сохранить WebM"};
                progress=new Window{Owner=window,Title="Neona · идёт запись",Width=330,Height=94,Content=finish,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};
                Action stop=async()=>{try{finish.IsEnabled=false;await core.CallDevToolsProtocolMethodAsync("Runtime.callFunctionOn",json.Serialize(new{objectId=oid,functionDeclaration="function(){this.finish()}"}));}catch{}};
                finish.Click+=(o,e)=>stop();
                progress.Closing+=(o,e)=>{if(!closing&&!stopping){e.Cancel=true;stop();}};
                progress.Show();
            }
            path=dlg.FileName;
            if(!String.Equals(Path.GetExtension(path),ext,StringComparison.OrdinalIgnoreCase))throw new IOException("Нужно расширение "+ext);
            overwrite=File.Exists(path);
            tmp=Path.Combine(Path.GetDirectoryName(path),".neona-"+Guid.NewGuid().ToString("N")+".part");
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                for(;;){
                    if(b.Length==0||size+b.Length>1073741824L)throw new IOException("Пустой блок или превышен лимит 1 ГБ.");
                    f.Write(b,0,b.Length);size+=b.Length;
                    chunk=await next();
                    if(chunk=="end")break;
                    b=Convert.FromBase64String(chunk);
                }
                f.Flush(true);
            }
            if(new FileInfo(tmp).Length!=size)throw new IOException("Размер видео не совпал.");
            if(overwrite)File.Replace(tmp,path,null);else File.Move(tmp,path);
            tmp=null;
            if(new FileInfo(path).Length!=size)throw new IOException("Не удалось проверить видео.");
            jobs5.Add(new Job5{id=Guid.NewGuid().ToString("N"),tab=id,group=group,name=Path.GetFileName(path),path=path,state="completed",bytes=size,total=size});
            System.Windows.MessageBox.Show(window,"Видео сохранено: "+path,"Neona");
        }finally{
            closing=true;if(progress!=null)progress.Close();
            try{await core.CallDevToolsProtocolMethodAsync("Runtime.callFunctionOn",json.Serialize(new{objectId=oid,functionDeclaration="function(){this.close()}"}));await core.CallDevToolsProtocolMethodAsync("Runtime.releaseObject",json.Serialize(new{objectId=oid}));}catch{}
            if(tmp!=null&&File.Exists(tmp))File.Delete(tmp);
        }
    }
    private async Task Save61(CoreWebView2 core,string src,bool video,Func<bool> current,string id,string group){
        if(!current())return;
        try{
            byte[] b;
            string ext;
            if(video){
                if(!busy62.Add(core))throw new IOException("Видео уже сохраняется.");
                try{await Video61(core,src,current,id,group);}finally{busy62.Remove(core);}return;
            }
            {
                b=await ImageBytes60(core,src,new System.Drawing.Point(),1);
                ext=Format60(b);
            }
            if(!current())return;
            var dlg=new SaveFileDialog{Title=video?"Сохранить видео":"Сохранить изображение",FileName=(video?"video-":"image-")+DateTime.Now.ToString("yyyyMMdd-HHmmss")+ext,Filter="Медиа|*"+ext,DefaultExt=ext,OverwritePrompt=true,AddExtension=true,InitialDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")};
            if(dlg.ShowDialog(window)!=true||!current())return;
            if(!String.Equals(Path.GetExtension(dlg.FileName),ext,StringComparison.OrdinalIgnoreCase))throw new IOException("Нужно расширение "+ext);
            WriteImage60(dlg.FileName,b,File.Exists(dlg.FileName));
            jobs5.Add(new Job5{id=Guid.NewGuid().ToString("N"),tab=id,group=group,name=Path.GetFileName(dlg.FileName),path=dlg.FileName,state="completed",bytes=b.Length,total=b.Length});
            if(group!="")ownerAddressStatus.Text="Сохранено: "+dlg.FileName;
            else System.Windows.MessageBox.Show(window,"Сохранено: "+dlg.FileName,"Neona");
        }catch(Exception ex){if(current())System.Windows.MessageBox.Show(window,ex.Message,"Не удалось сохранить");}
    }
    private async void SlotMenu61(CoreWebView2 core,string key,CoreWebView2ContextMenuRequestedEventArgs e){
        e.Handled=true;
        if(selected!=key||readonlyConnector||stopping)return;
        var hold=e.GetDeferral();
        try{
            string url=core.Source;
            Func<bool> current=()=>!stopping&&!readonlyConnector&&selected==key&&views[key].IsVisible&&views[key].CoreWebView2==core&&core.Source==url;
            var t=e.ContextMenuTarget;
            string src=t.HasSourceUri&&t.Kind==CoreWebView2ContextMenuTargetKind.Image?t.SourceUri:"";
            string video=t.HasSourceUri&&t.Kind==CoreWebView2ContextMenuTargetKind.Video?t.SourceUri:"";
            var hit=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync("(()=>{const h=window.__neonaPhotoHit;return h&&Date.now()-h.at<1500?h:null})()"));
            if(hit!=null){
                if(String.IsNullOrEmpty(src))src=AgentString(hit,"image");
                if(String.IsNullOrEmpty(video))video=AgentString(hit,"video");
            }
            if(!current())return;
            // Keep native editing commands in isolated slots. Do not expose new-window or profile actions.
             for(int i=e.MenuItems.Count-1;i>=0;i--){
                 var name=e.MenuItems[i].Name;
                 if(!new[]{"undo","redo","cut","copy","paste","pasteAndMatchStyle","pasteAsPlainText","selectAll","copyLinkLocation","copyImage","copyImageLocation","copyLink","back","forward","reload"}.Contains(name))e.MenuItems.RemoveAt(i);
             }
             if(t.IsEditable){e.Handled=e.MenuItems.Count==0;return;}
            Action<string,string,bool> add=(title,u,v)=>{
                if(String.IsNullOrEmpty(u))return;
                var m=core.Environment.CreateContextMenuItem(title,null,CoreWebView2ContextMenuItemKind.Command);
                m.CustomItemSelected+=(o,args)=>window.Dispatcher.BeginInvoke(new Action(async()=>await Save61(core,u,v,current,"slot:"+key,"")));
                e.MenuItems.Add(m);
            };
            if(key.StartsWith("vk:")){
                string link63=Link63(url);
                if(link63==""&&hit!=null)link63=Link63(AgentString(hit,"movie"));
                var m63=core.Environment.CreateContextMenuItem("Скачать видео целиком…",null,CoreWebView2ContextMenuItemKind.Command);
                m63.CustomItemSelected+=(o,args)=>window.Dispatcher.BeginInvoke(new Action(()=>{if(current())Download63(link63);}));
                e.MenuItems.Add(m63);
            }
            add(VideoLabel62(video),video,true);
            add("Сохранить изображение как…",src,false);
            e.Handled=e.MenuItems.Count==0;
        }catch{e.Handled=true;}finally{hold.Complete();}
    }
    private async void OnOrdinaryContextMenu(PublicAgentTab tab,CoreWebView2ContextMenuRequestedEventArgs e)
    {
        if(!tab.OwnerPersistent||readonlyConnector||stopping||!OwnerTabStillPresent(tab)){e.Handled=true;return;}
        e.Handled=false;
        var hold=e.GetDeferral();
        try{
            var core=tab.View.CoreWebView2;
            var target=e.ContextMenuTarget;
            if(target==null)return;
            var point=e.Location;
            string group=tab.Workspace;long epoch=tab.NavigationEpoch;
            string movie63=Link63(core.Source);string video61=target.Kind==CoreWebView2ContextMenuTargetKind.Video&&target.HasSourceUri?target.SourceUri:"";
            string href=target.HasLinkUri?target.LinkUri:"";
            string src=target.Kind==CoreWebView2ContextMenuTargetKind.Image&&target.HasSourceUri?target.SourceUri:"";
            try{
                var task=core.ExecuteScriptAsync("(()=>{const h=window.__neonaPhotoHit;return h&&Date.now()-h.at<1500?h:null})()");
                if(await Task.WhenAny(task,Task.Delay(300))==task){
                    var hit=json.Deserialize<Dictionary<string,object>>(await task);
                    if(hit!=null){
                        if(String.IsNullOrEmpty(src))src=AgentString(hit,"image");
                        if(movie63=="")movie63=Link63(AgentString(hit,"movie"));if(String.IsNullOrEmpty(video61))video61=AgentString(hit,"video");
                        if(String.IsNullOrEmpty(href))href=AgentString(hit,"link");
                    }
                }
            }catch{}
            if(!OwnerTabStillPresent(tab)||tab.NavigationEpoch!=epoch)return;
            Func<bool> current=()=>OwnerLinkSurface(tab)&&tab.Workspace==group&&tab.NavigationEpoch==epoch;
            int pos=0;
            Action<string,Action> add=(title,fn)=>{
                var m=core.Environment.CreateContextMenuItem(title,null,CoreWebView2ContextMenuItemKind.Command);
                m.CustomItemSelected+=(o,args)=>window.Dispatcher.BeginInvoke(new Action(()=>{
                    if(current()||((title.StartsWith("Сохранить")||title.StartsWith("Скачать")||title.StartsWith("Записать"))&&OwnerTabStillPresent(tab)&&SelectedOrdinaryTab()==tab&&tab.Workspace==group&&tab.NavigationEpoch==epoch))fn();
                }));
                e.MenuItems.Insert(pos++,m);
            };
            Action<Uri,bool> pair=(uri,photo)=>{
                add(photo?"Открыть изображение в новой вкладке":"Открыть ссылку в новой вкладке",async ()=>{
                    if(!linkOpening.Add(tab.Id))return;
                    try{await RunUiWork(async ()=>{if(current())await OpenOwnerLinkTab(tab,uri,group,epoch);});}
                    catch{ownerAddressStatus.Text="Не удалось открыть вкладку.";}finally{linkOpening.Remove(tab.Id);}
                });
                add(photo?"Копировать ссылку на изображение":"Копировать ссылку",()=>{
                    try{Clipboard.SetText(uri.AbsoluteUri);ownerAddressStatus.Text="Ссылка скопирована.";}
                    catch{ownerAddressStatus.Text="Не удалось скопировать ссылку.";}
                });
            };
            if(movie63!=""||new[]{"vk.com","vk.ru","vkvideo.ru","ok.ru"}.Any(domain=>ServiceDomain(new Uri(core.Source).Host,domain)))add("Скачать видео целиком…",()=>Download63(movie63));
            if(!String.IsNullOrEmpty(video61)){
                for(int k=e.MenuItems.Count-1;k>=0;k--){
                    var it=e.MenuItems[k];
                    if((it.Label??"").Replace("&","").StartsWith("Сохранить видео",StringComparison.OrdinalIgnoreCase)||String.Equals(it.Name,"saveVideoAs",StringComparison.OrdinalIgnoreCase))e.MenuItems.RemoveAt(k);
                }
                add(VideoLabel62(video61),async()=>await Save61(core,video61,true,()=>OwnerTabStillPresent(tab)&&SelectedOrdinaryTab()==tab&&tab.NavigationEpoch==epoch&&tab.Workspace==group&&!stopping&&!readonlyConnector,tab.Id,group));
            }
            Uri link,picture;
            if(!String.IsNullOrEmpty(href)&&AllowedLinkUrl(href,out link))pair(link,false);
            if(!String.IsNullOrEmpty(src)&&src.StartsWith("https://",StringComparison.OrdinalIgnoreCase)&&AllowedLinkUrl(src,out picture))pair(picture,true);
            if(!String.IsNullOrEmpty(src)){
                for(int k=e.MenuItems.Count-1;k>=0;k--){
                    var item=e.MenuItems[k];
                    if((item.Label??"").Replace("&","").StartsWith("Сохранить изображение",StringComparison.OrdinalIgnoreCase)||String.Equals(item.Name,"saveImageAs",StringComparison.OrdinalIgnoreCase)||String.Equals(item.Name,"saveImage",StringComparison.OrdinalIgnoreCase))e.MenuItems.RemoveAt(k);
                }
            }
            add(String.IsNullOrEmpty(src)?"Сохранить ресурс под курсором…":"Сохранить изображение как…",async ()=>{
                try{await SaveOwnerContextResource(tab,src,point);}catch{ownerAddressStatus.Text="Не удалось сохранить ресурс.";}
            });
        }catch{e.Handled=false;}finally{hold.Complete();}
    }

    private async Task<CoreWebView2Environment> GetOwnerWebEnvironment()
    {
        if(ownerWebEnvironment!=null)return ownerWebEnvironment;
        string data=Path.Combine(root,"owner-web-data");
        Directory.CreateDirectory(data);
        for(var p=new DirectoryInfo(data);p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException();
        var env=await CoreWebView2Environment.CreateAsync(null,data,new CoreWebView2EnvironmentOptions("--disable-background-networking --no-first-run --no-default-browser-check"));
        if(!String.Equals(Path.GetFullPath(env.UserDataFolder),Path.GetFullPath(data),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException();
        ownerWebEnvironment=env;return env;
    }

    private async Task InitializePublicTab(PublicAgentTab active)
    {
        string url=active.Url,workspace=active.Workspace;
        try
        {
            var environment=active.OwnerPersistent?await GetOwnerWebEnvironment():sharedEnvironment;
            if(stopping||!OwnerTabStillPresent(active))return;
            var options=environment.CreateCoreWebView2ControllerOptions();
            options.ProfileName=active.OwnerPersistent?OwnerGroupProfile(workspace):active.Manual?active.ManualProfile:AgentProfile(url,workspace);
            options.IsInPrivateModeEnabled=!active.OwnerPersistent;
            TracePhase("webview_initialize_begin");
            await active.View.EnsureCoreWebView2Async(environment,options);
            TracePhase("webview_initialize_end");
            if(stopping||!OwnerTabStillPresent(active))return;
            var core=active.View.CoreWebView2;
            if(core.Profile.ProfileName!=options.ProfileName||core.Profile.IsInPrivateModeEnabled!=options.IsInPrivateModeEnabled)
                throw new InvalidOperationException();
            ApplyNativePasswords677(core,active.OwnerPersistent,true);
            core.Settings.IsGeneralAutofillEnabled=false;
            core.Settings.IsWebMessageEnabled=false;
            core.Settings.AreHostObjectsAllowed=false;
            core.Settings.AreDevToolsEnabled=false;
            core.Settings.AreDefaultContextMenusEnabled=active.OwnerPersistent&&!readonlyConnector;
            // Site scripts can suppress contextmenu. Run before page scripts:
            // stop their handlers, but DO NOT prevent the browser's default action.
            // This applies only to actual owner-operated persistent tabs.
            if(active.OwnerPersistent&&!readonlyConnector){
                await core.AddScriptToExecuteOnDocumentCreatedAsync("(()=>{let hit=null,player=null;Object.defineProperty(window,'__neonaVideo62',{get:()=>player});Object.defineProperty(window,'__neonaPhotoHit',{get:()=>hit,configurable:false});\nconst stop=Event.prototype.stopImmediatePropagation;\nfor(const name of ['pointerdown','mousedown','pointerup','mouseup','contextmenu'])window.addEventListener(name,e=>{\nif(!e.isTrusted||name!=='contextmenu'&&e.button!==2)return;\nif(name==='contextmenu'){hit=null;player=null;}const target=e.composedPath()[0];if(target?.isContentEditable||target?.closest?.('input,textarea,[role=textbox]')){if(name==='contextmenu')stop.call(e);return;}const stack=document.elementsFromPoint(e.clientX,e.clientY);\nfor(const host of stack.slice()){if(!host.shadowRoot)continue;\nconst inner=host.shadowRoot.elementsFromPoint(e.clientX,e.clientY).filter(n=>n.getRootNode()===host.shadowRoot);\nstack.unshift(...inner);\nfor(const el of host.shadowRoot.querySelectorAll('video,img')){const r=el.getBoundingClientRect();if(r.left<=e.clientX&&r.right>=e.clientX&&r.top<=e.clientY&&r.bottom>=e.clientY&&r.width>50&&r.height>50&&getComputedStyle(el).visibility!=='hidden')stack.push(el)}}\nlet image='',video='',link='',bg='',v=null;\nfor(const el of stack){\nif(!link)link=el.closest('a[href]')?.href||'';\nif(!image&&el.tagName==='IMG'&&getComputedStyle(el).visibility==='visible'&&getComputedStyle(el).opacity!=='0'&&(el===target||el.closest('a,figure,picture,[role=img]')))image=el.currentSrc||el.src;\nif(el.tagName==='VIDEO'&&(!v||(!v.videoWidth&&el.videoWidth)||(v.paused&&!el.paused)))v=el;\nif(!bg){const m=getComputedStyle(el).backgroundImage.match(/^url\\([\"']?(.*?)[\"']?\\)$/);if(m)bg=m[1]}\n}\n\nif(name==='contextmenu')player=v;if(v)video=v.currentSrc||v.src||'stream';\nimage=image||v?.poster||'';\nif(!image&&!video)return;\nstop.call(e);\nif(name==='contextmenu')hit={image,link,video,at:Date.now(),movie:(()=>{let n=stack.find(el=>el.closest('article,[data-post-id],.feed,.feed-w,.video_item,.wall_item'))?.closest('article,[data-post-id],.feed,.feed-w,.video_item,.wall_item');let a=[...new Set([...(n?.querySelectorAll('a[href]')||[])].map(x=>x.href).filter(x=>/[\\/=](?:video|clip)-?[0-9]+_[0-9]+|ok[.]ru\\/video\\/[0-9]+/.test(x)))];return a.length===1?a[0]:link})()};\n},true)})();");
            }
            core.Settings.AreBrowserAcceleratorKeysEnabled=false;
            core.NavigationStarting+=(o,e)=>{
                if(active.Manual){
                    if(active.OwnerPersistent&&MessengerBlocked672(e.Uri)){e.Cancel=true;if(ownerAddressStatus!=null)ownerAddressStatus.Text=MessengerOnlyMessage672;OwnerDiagnostic("ordinary_messenger_only");return;}
                    RevokeManual(active);active.NavigationEpoch++;
                    if(active.PopupBlankAllowed&&e.Uri=="about:blank"&&DateTime.UtcNow<=active.PopupDeadline){active.State="loading";active.NavigationId=e.NavigationId;return;}
                    Uri next;e.Cancel=active.LinkChild?!AllowedLinkUrl(e.Uri,out next):!OwnerUrl(e.Uri,out next);
                    if(e.Cancel){OwnerDiagnostic("navigation_scheme_denied");return;}
                    if(e.IsUserInitiated&&SelectedOrdinaryTab()==active&&IgLink629(core.Source,e.Uri)){e.Cancel=true;Link623(e.Uri,true);return;}
active.Nav619="loading";active.Error619=null;active.Http619=0;active.Evidence619=null;
                    active.PopupBlankAllowed=false;active.Url=next.AbsoluteUri;active.NavigationId=e.NavigationId;active.Navigations++;active.State="loading";if(SelectedOrdinaryTab()==active)RefreshNavigationButtons();
                    return;
                }
                e.Cancel=!String.Equals(e.Uri,active.Url,StringComparison.Ordinal);if(!e.Cancel)active.Navigations++;
            };
            core.SourceChanged+=(o,e)=>{
                if(active.Manual&&core.Source!=active.Url){
                    RevokeManual(active);active.NavigationEpoch++;
                    Uri next;if(OwnerUrl(core.Source,out next))active.Url=next.AbsoluteUri;
                }
                if(!e.IsNewDocument)SaveChat694(active,core);
            };
            core.FrameNavigationStarting+=(o,e)=>{
                if(active.OwnerPersistent&&MessengerBlocked672(e.Uri)){e.Cancel=true;return;}
                Uri parent59,inner59;
                if(active.OwnerPersistent&&(e.Uri=="about:srcdoc"||
                   (e.Uri.StartsWith("blob:https://",StringComparison.Ordinal)&&Uri.TryCreate(e.Uri.Substring(5),UriKind.Absolute,out inner59)&&Uri.TryCreate(core.Source,UriKind.Absolute,out parent59)&&inner59.GetLeftPart(UriPartial.Authority)==parent59.GetLeftPart(UriPartial.Authority))))return;
                Uri u;e.Cancel=e.Uri!="about:blank"&&!(active.OwnerPersistent?OwnerUrl(e.Uri,out u):String.Equals(e.Uri,active.Url,StringComparison.Ordinal));};
            Register5(active,core);core.NewWindowRequested+=(o,e)=>OnOrdinaryNewWindow(active,e);
            core.ContextMenuRequested+=(o,e)=>OnOrdinaryContextMenu(active,e);
            core.PermissionRequested+=(o,e)=>AskMic53(core,e,()=>SelectedOrdinaryTab()==active);
            core.DownloadStarting+=(o,e)=>{if(Download5(active,e))return;
                // Keep downloads forbidden in agent/test views. A real user may
                // save an image only from the foreground selected owner tab.
                // WebView2 retains its native Save As dialog and original bytes.
                if(!active.OwnerPersistent||readonlyConnector||!OwnerLinkSurface(active)){
                    e.Cancel=true;return;
                }
                e.Cancel=false;
            };
            if(active.OwnerPersistent)InstallEmojiRoutesV4(core);
            core.DOMContentLoaded+=(o,e)=>{if(active.OwnerPersistent&&OwnerTabStillPresent(active)){var pickerReady20261224=InstallEmojiPicker20261223(core);}};
            core.DocumentTitleChanged+=(o,e)=>UpdateOwnerTitle(active);
            core.HistoryChanged+=(o,e)=>{SaveChat694(active,core);if(SelectedOrdinaryTab()==active)RefreshNavigationButtons();};
            core.ContentLoading+=(o,e)=>{if(e.NavigationId==active.NavigationId)active.ErrorPage619=e.IsErrorPage;};
            core.NavigationCompleted+=(o,e)=>{
                if(stopping||!OwnerTabStillPresent(active))return;
                TracePhase("navigation_completed");
                if(active.Manual&&active.NavigationId!=0&&e.NavigationId!=active.NavigationId){if(active.OwnerPersistent)OwnerDiagnostic("navigation_completion_old_id");return;}
                Uri u;
                if(active.PopupBlankAllowed&&core.Source=="about:blank"){active.State="loading";OwnerDiagnostic("popup_blank_waiting");return;}
                if(active.OwnerPersistent){
                    if(!OwnerUrl(core.Source,out u)){active.State="loading";OwnerDiagnostic("navigation_source_not_ready");return;}
                    active.Url=u.AbsoluteUri;active.PopupBlankAllowed=false;
                }
                active.Http619=e.HttpStatusCode;
                active.Nav619=e.IsSuccess?"loaded":"failed";
                active.Error619=e.IsSuccess?null:e.WebErrorStatus.ToString();
                if(!e.IsSuccess)active.LastError619=active.Error619;
                active.State=active.Nav619;
                if(active.OwnerPersistent&&(active.ErrorPage619||active.Http619>=400)){
                    active.State="failed";active.Evidence619=active.ErrorPage619?"error_page":"http_error";
                    if(e.IsSuccess)active.LastError619=active.ErrorPage619?"error_page":"HTTP_"+active.Http619;
                }
                if(active.OwnerPersistent&&!e.IsSuccess&&!active.PopupPending){var probe619=Reconcile619(active);}
                if(!e.IsSuccess)OwnerDiagnostic("navigation_failed");
                if(active.OwnerPersistent&&!active.PopupPending){try{SaveWorkspaceTabs();}catch{OwnerDiagnostic("navigation_save_failed");}}
                if(active.OwnerPersistent){
                    OwnerDiagnostic(e.IsSuccess?"owner_navigation_completed":"owner_navigation_failed");
                    if(active.LinkChild)OwnerDiagnostic(MoveSourceReason(active)??"popup_move_ready");
                }
                if(e.IsSuccess&&active.OwnerPersistent){var emojiWork20261223=ApplyEmoji20261223(core);}
                if(e.IsSuccess&&active.OwnerPersistent){var pickerWork20261223=InstallEmojiPicker20261223(core);}
                UpdateOwnerTitle(active);
                if(SelectedOrdinaryTab()==active){ownerAddress.Text=active.Url;RenderWorkspaceTabs();RefreshNavigationButtons();}
            };
            if(!active.PopupPending){TracePhase("navigation_begin");core.Navigate(active.Url);}
        }
        catch
        {
            if(!OwnerTabStillPresent(active))return;
            active.Nav619="init_failed";active.Error619=active.LastError619="webview_init_failed";active.State="failed";OwnerDiagnostic("webview_init_failed");
            if(!stopping&&active.Frame.Visibility==Visibility.Visible)summary.Text="Не удалось открыть: "+new Uri(url).Host;
        }
    }

    // The old shared filesystem command route is intentionally absent.
    // Normal owner launch is local UI only. The broker transport is enabled
    // exclusively in the isolated fixture mode pending authenticated MCP integration.
    // Dedicated owner-launched candidate, with real WebView2 neutral tabs.
    // No registration, grants, page reads or mutations over this private pipe.
    private async Task PrepareReadonlyConnector()
    {
        if(!Console.IsInputRedirected||!Console.IsOutputRedirected)throw new InvalidOperationException();
        window.Title="Neona Browser — ограниченный обзор";
        workspaceLabelPath=Path.Combine(root,"agent-workspace-labels.json");
        workspaceTabsPath=Path.Combine(root,"agent-workspace-tabs.json");
        var group=new AgentWorkspace{Id=ReadonlyGroup,Label="Нейтральная проверка"};
        agentWorkspaces.Add(group.Id,group);
        LoadWorkspaceLabels();LoadWorkspaceTabs();
        foreach(var n in new[]{1,2}){
            var t=await OpenPublicAgentTab(baseUrl+"parallel-fixture/"+n,group.Id);
            if(t==null)throw new InvalidOperationException();
        }
        var end=DateTime.UtcNow.AddSeconds(15);
        while(DateTime.UtcNow<end&&!stopping&&publicAgentTabs.Values.Any(t=>t.Workspace==group.Id&&t.State!="loaded"))
            await Task.Delay(100);
        if(stopping||publicAgentTabs.Values.Count(t=>t.Workspace==group.Id&&t.State=="loaded")!=2)throw new InvalidOperationException();
        RefreshWorkspacePicker();
        var first=publicAgentTabs.Values.First(t=>t.Workspace==group.Id);
        ShowPublicAgentTab(first); // owner startup only, never on a remote request
        TracePhase("existing_tabs_ready");
        readonlyReady=true;
        var thread=new Thread(BrokerReader){IsBackground=true,Name="Neona readonly connector"};
        thread.Start();
        Emit(new Dictionary<string,object>{{"event","readonly_ready"},{"protocol",1},{"generation",generation},{"group",ReadonlyGroup}});
    }

    private void HandleReadonlyOverview(string raw)
    {
        if(stopping||!readonlyReady)return;
        try{
            var q=json.Deserialize<Dictionary<string,object>>(raw);
            if(q==null||q.Count!=3||AgentString(q,"generation")!=generation||
               !ValidAgentId(AgentString(q,"id")))return;
            string op=AgentString(q,"type");
            if(backgroundUiTest&&op=="fixture_read"){var ignored=RunUiWork(()=>ReadBackgroundFixture(AgentString(q,"id")));return;}
            if(op!="overview")return;
            var w=agentWorkspaces[ReadonlyGroup];
            var tabs=publicAgentTabs.Values.Where(t=>t.Workspace==ReadonlyGroup&&!t.Manual&&AgentRouteAllowed(t.Url)).ToArray();
            // The browser itself projects the output; no DOM, URL, title,
            // profile, connection slots, hidden owner tabs or credentials.
            Emit(new Dictionary<string,object>{
                {"event","readonly_overview"},{"id",AgentString(q,"id")},{"generation",generation},
                {"group",w.Id},{"label",w.Label},{"closed",w.Closed},
                {"tabs",tabs.Select(t=>new Dictionary<string,object>{{"id",t.Id},{"state",t.State}}).ToArray()}
            });
        }catch{/* fail closed, no raw error or command logging */}
    }

    // Only the explicit local acceptance launch supports these two operations.
    // No HTTP tool, live session, caller-supplied script or selector reaches them.
    private async Task ReadBackgroundFixture(string id)
    {
        if(backgroundReadConsumed||backgroundReadBusy!=0||stopping)return;
        backgroundReadConsumed=true;backgroundReadBusy++;
        TracePhase("agent_read_begin");
        var tab=publicAgentTabs.Values.FirstOrDefault(t=>t.Workspace==ReadonlyGroup&&!t.Manual&&!t.OwnerPersistent&&t.Url==baseUrl+"parallel-fixture/1"&&t.State=="loaded"&&t.View!=null&&t.View.CoreWebView2!=null&&t.View.CoreWebView2.Profile.IsInPrivateModeEnabled);
        bool confirmed=false;int count=tab==null?-1:tab.Navigations;
        try{
            if(tab!=null&&tab.View!=null){
                var core=tab.View.CoreWebView2;
                var probe=core.ExecuteScriptAsync("(()=>document.querySelector('#neutral-proof')?.textContent==='Background fixture ready')()");
                if(await Task.WhenAny(probe,Task.Delay(3000))==probe&&await probe=="true"){
                    await Task.Delay(700); // keep foreground monitoring over the operation interval
                    var second=core.ExecuteScriptAsync("(()=>document.querySelector('#neutral-proof')?.textContent==='Background fixture ready')()");
                    confirmed=await Task.WhenAny(second,Task.Delay(3000))==second&&await second=="true"&&tab.Navigations==count&&core.Source==tab.Url;
                }
            }
        }catch{}
        finally{
            backgroundReadBusy--;
            TracePhase("agent_read_end");
            Emit(new Dictionary<string,object>{{"event","fixture_read_result"},{"id",id},{"generation",generation},{"confirmed",confirmed},
                {"tab",tab==null?"":tab.Id},{"navigations",count}});
        }
    }

    private void StartAgentRoute()
    {
        try {
            string rootPath=root;
            if(!Directory.Exists(rootPath))return;
            for(var p=new DirectoryInfo(rootPath);p!=null;p=p.Parent)
                if((p.Attributes&FileAttributes.ReparsePoint)!=0)return;
            workspaceLabelPath=Path.Combine(rootPath,"agent-workspace-labels.json");
            workspaceTabsPath=Path.Combine(rootPath,"agent-workspace-tabs.json");
            if(agentParallelTest){
                if(!Console.IsInputRedirected||!Console.IsOutputRedirected)throw new InvalidOperationException();
                var thread=new Thread(BrokerReader){IsBackground=true,Name="Neona local broker reader"};
                thread.Start();
                Emit(new Dictionary<string,object>{{"event","broker_ready"},{"protocol",BrokerProtocol},{"generation",generation}});
            }else{
                // No token registry is loaded, no file inbox, no external listener.
                ownerManifestPath=Path.Combine(rootPath,"owner-workspace-tabs-v2.json");
                LoadWorkspaceLabels();LoadWorkspaceTabs();LoadOwnerTabs();RefreshWorkspacePicker();
            }
        }catch{brokerBound=false;}
    }

    private static readonly string[] BrokerOperations={"overview","resolve_group","list","open","read","select","close","close_group","restore_group"};

    private void BrokerReader()
    {
        string line;
        while(!stopping&&(line=Console.In.ReadLine())!=null){
            string raw=line;
            if(raw.Length>32768)continue;
            window.Dispatcher.BeginInvoke(new Action(()=>HandleBrokerEnvelope(raw)));
        }
        if(!stopping)window.Dispatcher.BeginInvoke(new Action(RequestStop));
    }

    // Only the trusted parent broker writes these inherited streams. The
    // untrusted client command is nested and cannot select the outer context.
    private void HandleBrokerEnvelope(string raw)
    {
        window.Dispatcher.VerifyAccess();
        if(readonlyConnector){HandleReadonlyOverview(raw);return;}
        if(stopping||!agentParallelTest)return;
        try{
            var envelope=json.Deserialize<Dictionary<string,object>>(raw);
            if(envelope==null||AgentString(envelope,"generation")!=generation)return;
            string type=AgentString(envelope,"type");
            if(type=="bind"){
                if(brokerBound)return;
                object rowsObject;
                if(!envelope.TryGetValue("contexts",out rowsObject)||!(rowsObject is System.Collections.IEnumerable))return;
                var staged=new List<AgentWorkspace>();
                foreach(object item in (System.Collections.IEnumerable)rowsObject){
                    var row=item as Dictionary<string,object>;
                    if(row==null||staged.Count>=64)throw new InvalidOperationException();
                    string id=AgentString(row,"workspace"),chat=AgentString(row,"chat"),label=AgentString(row,"label");
                    Guid chatGuid;
                    if(!ValidAgentId(id)||!Guid.TryParse(chat,out chatGuid)||!ValidWorkspaceLabel(label)||
                        staged.Any(w=>w.Id==id||w.Chat==chatGuid.ToString("D")))throw new InvalidOperationException();
                    var w=new AgentWorkspace{Id=id,Chat=chatGuid.ToString("D"),Label=label};
                    object ops;
                    if(!row.TryGetValue("operations",out ops)||!(ops is System.Collections.IEnumerable)||ops is string)throw new InvalidOperationException();
                    foreach(object op in (System.Collections.IEnumerable)ops){
                        if(!(op is string)||!BrokerOperations.Contains((string)op))throw new InvalidOperationException();
                        w.Operations.Add((string)op);
                    }
                    staged.Add(w);
                }
                if(staged.Count<1)throw new InvalidOperationException();
                foreach(var w in staged)agentWorkspaces.Add(w.Id,w);
                LoadWorkspaceLabels();LoadWorkspaceTabs();RefreshWorkspacePicker();
                brokerBound=true;
                Emit(new Dictionary<string,object>{{"event","broker_bound"},{"generation",generation},{"count",staged.Count}});
                return;
            }
            if(!brokerBound)return;
            if(type=="grant"){
                string grantId=AgentString(envelope,"grant"),actor=AgentString(envelope,"actor"),
                    target=AgentString(envelope,"target_group"),tab=AgentString(envelope,"tab"),op=AgentString(envelope,"op");
                AgentWorkspace caller,owner;
                bool ok=ValidAgentId(grantId)&&!crossGrants.ContainsKey(grantId)&&crossGrants.Count<256&&
                    actor!=null&&target!=null&&actor!=target&&target!=OwnerWorkspace&&
                    agentWorkspaces.TryGetValue(actor,out caller)&&agentWorkspaces.TryGetValue(target,out owner)&&
                    caller.Operations.Contains(op)&&new[]{"read","select","close"}.Contains(op)&&
                    publicAgentTabs.Values.Any(t=>t.Workspace==target&&t.Id==tab);
                if(ok)crossGrants.Add(grantId,new CrossGrant{Id=grantId,Actor=actor,Target=target,Tab=tab,Op=op});
                Emit(new Dictionary<string,object>{{"event","grant_result"},{"generation",generation},{"grant",grantId},{"ok",ok}});
                return;
            }
            if(type!="request")return;
            string idRequest=AgentString(envelope,"id"),context=AgentString(envelope,"context");
            if(!ValidAgentId(idRequest))return;
            AgentWorkspace workspace;
            if(context==null||context==OwnerWorkspace||!agentWorkspaces.TryGetValue(context,out workspace)){
                RefuseAgent(idRequest,"","workspace_denied");return;
            }
            object inner;
            var command=envelope.TryGetValue("command",out inner)?inner as Dictionary<string,object>:null;
            if(command==null){RefuseAgent(idRequest,"","invalid_command");return;}
            AdmitBrokerCommand(workspace,idRequest,command,AgentString(envelope,"grant"));
        }catch{/* malformed control messages never grant access */}
    }

    private static bool ValidAgentId(string id)
    {
        return id!=null&&id.Length==32&&id.All(c=>(c>='0'&&c<='9')||(c>='a'&&c<='f'));
    }

    private static string AgentString(Dictionary<string,object> d,string name)
    {
        object value;
        return d.TryGetValue(name,out value)?value as string:null;
    }

    private static double AgentClock()
    {
        return System.Diagnostics.Stopwatch.GetTimestamp()*1000.0/System.Diagnostics.Stopwatch.Frequency;
    }

    private Dictionary<string,object> AgentReply(string id,string op)
    {
        return new Dictionary<string,object>{{"id",id},{"generation",generation},{"ok",false},{"op",op??""}};
    }

    private void FinishAgent(string id,Dictionary<string,object> reply)
    {
        if(!brokerBound)return;
        reply["event"]="response";
        Emit(reply);
    }

    private void RefuseAgent(string id,string op,string reason)
    {
        var reply=AgentReply(id,op);reply["error"]=reason;FinishAgent(id,reply);
    }

    private object OverviewGroup(AgentWorkspace group)
    {
        return new Dictionary<string,object>{
            {"workspace",group.Id},{"label",group.Label},{"closed",group.Closed},
            {"selected_tab",group.SelectedId??""},
            {"tabs",publicAgentTabs.Values.Where(t=>t.Workspace==group.Id).Select(t=>
                new Dictionary<string,object>{
                    {"tab",t.Id},{"url",AgentRouteAllowed(t.Url)&&!t.Manual?t.Url:(t.Manual?new Uri(t.Url).GetLeftPart(UriPartial.Authority):"")},{"state",t.State},
                    {"selected",t.Id==group.SelectedId},{"visible",t.Frame.Visibility==Visibility.Visible},
                    {"running",agentRunning.Contains(t.Key)},
                    {"queued",agentQueues.ContainsKey(t.Key)?agentQueues[t.Key].Count:0}
                }).ToArray()}
        };
    }

    private void AdmitBrokerCommand(AgentWorkspace workspace,string id,Dictionary<string,object> command,string grantId)
    {
        window.Dispatcher.VerifyAccess();
        string op=AgentString(command,"op");
        if(command.Keys.Any(k=>!new[]{"op","url","tab","account","target_group","name"}.Contains(k))){
            RefuseAgent(id,op,"unexpected_field");return;
        }
        if(op==null||!workspace.Operations.Contains(op)){RefuseAgent(id,op,"forbidden_operation");return;}
        var actor=workspace;
        CrossGrant delegation=null;
        PublicAgentTab manualTarget=null;
        if(command.ContainsKey("target_group")&&AgentString(command,"target_group")==OwnerWorkspace){
            manualTarget=publicAgentTabs.Values.FirstOrDefault(t=>t.Manual&&t.Id==AgentString(command,"tab"));
            if(op!="read"||grantId!=null||manualTarget==null||!ManualAllowed(manualTarget,actor.Id,manualTarget.NavigationEpoch)){RefuseAgent(id,op,"manual_access_denied");return;}
            workspace=agentWorkspaces[OwnerWorkspace];
        }else if(command.ContainsKey("target_group")){
            string target=AgentString(command,"target_group");
            if(target==null||target==actor.Id||target==OwnerWorkspace||grantId==null||
                !crossGrants.TryGetValue(grantId,out delegation)||delegation.Actor!=actor.Id||
                delegation.Target!=target||delegation.Tab!=AgentString(command,"tab")||delegation.Op!=op||
                !agentWorkspaces.TryGetValue(target,out workspace)){
                RefuseAgent(id,op,"assignment_required");return;
            }
        }else if(grantId!=null){RefuseAgent(id,op,"assignment_required");return;}
        string fingerprint=actor.Id+"|"+json.Serialize(command);
        string previous;
        if(agentSeen.TryGetValue(id,out previous)){
            if(previous!=fingerprint)RefuseAgent(id,op,"id_conflict");
            return;
        }
        if(agentSeen.Count>=4096){RefuseAgent(id,op,"generation_capacity");return;}
        agentSeen.Add(id,fingerprint);
        if(delegation!=null){if(!new[]{"read","select","close"}.Contains(op)){RefuseAgent(id,op,"assignment_required");return;}crossGrants.Remove(delegation.Id);}
        if(op=="resolve_group"){
            string name=AgentString(command,"name");
            if(command.Count!=2||String.IsNullOrWhiteSpace(name)||name.Length>100){RefuseAgent(id,op,"invalid_name");return;}
            var matches=agentWorkspaces.Values.Where(w=>String.Equals(w.Label,name.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
            if(matches.Length==0){RefuseAgent(id,op,"unknown_group");return;}
            if(matches.Length!=1){RefuseAgent(id,op,"ambiguous_group");return;}
            var reply=AgentReply(id,op);reply["ok"]=true;reply["workspace"]=actor.Id;
            reply["target_group"]=matches[0].Id;reply["label"]=matches[0].Label;
            FinishAgent(id,reply);return;
        }
        if(command.ContainsKey("name")){RefuseAgent(id,op,"unexpected_field");return;}
        if(op=="overview"){
            if(command.Count!=1){RefuseAgent(id,op,"unexpected_field");return;}
            var reply=AgentReply(id,op);reply["ok"]=true;reply["workspace"]=actor.Id;
            reply["groups"]=agentWorkspaces.Values.Select(OverviewGroup).ToArray();
            reply["connection_slots"]=views.Keys.Select(k=>new Dictionary<string,object>{
                {"slot",k},{"state",workingStarted.Contains(k)?"opened":"not_open"}
            }).ToArray();
            FinishAgent(id,reply);return;
        }
        if(op=="list"){
            if(command.Count!=1){RefuseAgent(id,op,"unexpected_field");return;}
            var reply=AgentReply(id,op);
            var own=publicAgentTabs.Values.Where(x=>x.Workspace==workspace.Id).ToArray();
            reply["ok"]=true;reply["workspace"]=workspace.Id;reply["label"]=workspace.Label;reply["closed"]=workspace.Closed;
            reply["selected_tab"]=workspace.SelectedId??"";reply["tab_count"]=own.Length;
            string agentTarget;reply["agent_selected_tab"]=agentSelections.TryGetValue(actor.Id,out agentTarget)?agentTarget:"";
            reply["tabs"]=own.Select(x=>new Dictionary<string,object>{
                {"tab",x.Id},{"url",x.Url},{"state",x.State},{"account","public"},
                {"selected",workspace.SelectedId==x.Id},{"visible",x.Frame.Visibility==Visibility.Visible},
                {"initialized",x.View!=null},{"navigations",x.Navigations}
            }).ToList();
            FinishAgent(id,reply);return;
        }
        if(op=="close_group"||op=="restore_group"){
            if(command.Count!=1){RefuseAgent(id,op,"unexpected_field");return;}
            if(workspace.Busy||agentRunning.Any(k=>k.StartsWith(workspace.Id+"|",StringComparison.Ordinal))||
               agentQuarantined.Any(k=>k.StartsWith(workspace.Id+"|",StringComparison.Ordinal))){
                RefuseAgent(id,op,"workspace_busy");return;
            }
            workspace.Busy=true;RunWorkspaceJob(workspace,id,op);return;
        }
        if(workspace.Busy||workspace.Closed){RefuseAgent(id,op,"workspace_unavailable");return;}
        string key=null,url=null,tabId=null;
        if((AgentString(command,"account")??"public")!="public"){RefuseAgent(id,op,"forbidden_account");return;}
        if(op=="open"){
            url=AgentString(command,"url");
            if(!AgentRouteAllowed(url)){RefuseAgent(id,op,"forbidden_url");return;}
            key=AgentTabKey(url,workspace.Id);
            string requested=AgentString(command,"tab");
            PublicAgentTab existing;
            if(command.ContainsKey("tab")&&(requested==null||!publicAgentTabs.TryGetValue(key,out existing)||existing.Id!=requested)){
                RefuseAgent(id,op,"tab_conflict");return;
            }
        }else if(op=="select"||op=="read"||op=="close"){
            if(command.ContainsKey("url")){RefuseAgent(id,op,"unexpected_field");return;}
            tabId=AgentString(command,"tab");
            if(tabId==null||!tabId.StartsWith("ordinary:"+workspace.Id+":",StringComparison.Ordinal)){
                RefuseAgent(id,op,"forbidden_tab");return;
            }
            var targetTab=publicAgentTabs.Values.FirstOrDefault(t=>t.Workspace==workspace.Id&&t.Id==tabId);
            if(targetTab==null){RefuseAgent(id,op,"unknown_tab");return;}
            key=targetTab.Key;
        }else{RefuseAgent(id,op,"forbidden_operation");return;}
        Queue<AgentJob> queue;
        if(!agentQueues.TryGetValue(key,out queue)){
            queue=new Queue<AgentJob>();agentQueues.Add(key,queue);
        }
        if(queue.Count>=16){RefuseAgent(id,op,"tab_queue_full");return;}
        queue.Enqueue(new AgentJob{Id=id,Op=op,Key=key,Url=url,Workspace=workspace.Id,TabId=tabId,Actor=actor.Id,Grant=delegation,ManualRead=manualTarget!=null,ManualEpoch=manualTarget==null?0:manualTarget.NavigationEpoch});
        if(agentRunning.Add(key))DrainAgentQueue(key,queue);
    }

    private async void DrainAgentQueue(string key,Queue<AgentJob> queue)
    {
        try {
            await RunUiWork(async ()=>{
                while(queue.Count>0){
                    var job=queue.Dequeue();
                    if(stopping){RefuseAgent(job.Id,job.Op,"stopping");continue;}
                    var reply=AgentReply(job.Id,job.Op);
                    reply["workspace"]=job.Workspace;
                    reply["actor"]=job.Actor;
                    if(job.TabId!=null)reply["tab"]=job.TabId;
                    reply["started_ms"]=AgentClock();
                    try {

                        await ExecuteAgentJob(job,reply);
                    }
                    catch{reply["ok"]=false;reply["error"]="operation_failed";}
                    reply["finished_ms"]=AgentClock();
                    FinishAgent(job.Id,reply);
                }
            });
        }
        catch {
            while(queue.Count>0){var job=queue.Dequeue();RefuseAgent(job.Id,job.Op,"queue_failed");}
        }
        finally {agentRunning.Remove(key);agentQueues.Remove(key);}
    }

    private async void RunWorkspaceJob(AgentWorkspace w,string id,string op)
    {
        var reply=AgentReply(id,op);reply["workspace"]=w.Id;
        try{
            await RunUiWork(async ()=>{
                if(op=="close_group"){
                    if(!w.Closed){
                        var own=publicAgentTabs.Values.Where(t=>t.Workspace==w.Id).ToArray();
                        // A manual owner action can be initializing a control outside the agent queue.
                        if(own.Any(t=>t.State=="loading")){reply["error"]="workspace_busy";return;}
                        w.SavedUrls.Clear();w.SavedUrls.AddRange(own.Select(t=>t.Url));
                        var selectedTab=own.FirstOrDefault(t=>t.Id==w.SelectedId);
                        w.RestoreSelectionUrl=selectedTab==null?null:selectedTab.Url;
                        foreach(var t in own){
                            if(t.View!=null)t.View.Dispose();display.Children.Remove(t.Frame);publicAgentTabs.Remove(t.Key);
                        }
                        w.Closed=true;w.SelectedId=null;
                        SaveWorkspaceTabs();
                        if(activeWorkspace==w.Id)FocusWorkspace(w);
                    }
                    reply["ok"]=true;reply["closed"]=true;
                }else{
                    if(w.Closed){
                        w.Closed=false;
                        foreach(string url in w.SavedUrls){
                            if(!AgentRouteAllowed(url))continue;
                            var t=DescribePublicTab(url,w);
                            if(t.Url==w.RestoreSelectionUrl)w.SelectedId=t.Id;
                        }
                        SaveWorkspaceTabs();
                        if(activeWorkspace==w.Id)FocusWorkspace(w);
                    }
                    reply["ok"]=true;reply["closed"]=false;
                }
            });
        }catch{reply["ok"]=false;reply["error"]="workspace_operation_failed";}
        finally{w.Busy=false;FinishAgent(id,reply);}
    }

    private async Task ReadManualPage(PublicAgentTab tab,AgentJob job,Dictionary<string,object> reply)
    {
        var core=tab.View.CoreWebView2;
        if(agentParallelTest)await Task.Delay(650);
        if(!ManualAllowed(tab,job.Actor,job.ManualEpoch)){reply["error"]="manual_access_revoked";return;}
        var fetch=core.ExecuteScriptAsync("(()=>{if(document.querySelector('input,textarea,select,[contenteditable=true],form,iframe,frame'))return null;const n=document.querySelector('main')||document.body;return {title:document.title.slice(0,150),text:(n?n.innerText:'').replace(/\\s+/g,' ').slice(0,1800)};})()");
        if(await Task.WhenAny(fetch,Task.Delay(5000))!=fetch){
            agentQuarantined.Add(tab.Key);RevokeManual(tab);reply["error"]="read_timeout";
            var ignored=fetch.ContinueWith(t=>{var e=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);return;
        }
        var content=json.Deserialize<Dictionary<string,object>>(await fetch);
        if(!ManualAllowed(tab,job.Actor,job.ManualEpoch)||content==null){
            RevokeManual(tab);reply["error"]="manual_access_revoked";return;
        }
        reply["ok"]=true;reply["title"]=Convert.ToString(content["title"]);reply["text"]=Convert.ToString(content["text"]);
    }

    private async Task ExecuteAgentJob(AgentJob job,Dictionary<string,object> reply)
    {
        if(stopping){reply["error"]="stopping";return;}
        AgentWorkspace authority,actor;
        if(!agentWorkspaces.TryGetValue(job.Workspace,out authority)||!agentWorkspaces.TryGetValue(job.Actor,out actor)||
           !actor.Operations.Contains(job.Op)||authority.Closed||authority.Busy){reply["error"]="workspace_denied";return;}
        if(job.Actor!=job.Workspace&&!job.ManualRead&&(job.Grant==null||job.Grant.Actor!=job.Actor||job.Grant.Target!=job.Workspace||
           job.Grant.Tab!=job.TabId||job.Grant.Op!=job.Op)){reply["error"]="assignment_required";return;}
        if(agentQuarantined.Contains(job.Key)){reply["error"]="tab_quarantined";return;}
        if(job.Op=="open"){
            bool reused=publicAgentTabs.ContainsKey(job.Key);
            var opened=await OpenPublicAgentTab(job.Url,job.Workspace);
            if(!stopping&&opened!=null&&opened.Key==job.Key){
                reply["ok"]=true;reply["tab"]=opened.Id;reply["state"]=opened.State;reply["reused"]=reused;
            }else reply["error"]="open_failed";
            return;
        }
        PublicAgentTab tab;
        if(!publicAgentTabs.TryGetValue(job.Key,out tab)||tab.Workspace!=job.Workspace||tab.Id!=job.TabId){
            reply["error"]="unknown_tab";return;
        }
        if(tab.OwnerPersistent){reply["error"]="owner_profile_forbidden";return;}
        if(tab.Manual){
            if(!job.ManualRead||job.Op!="read"||!ManualAllowed(tab,job.Actor,job.ManualEpoch)){reply["error"]="manual_access_denied";return;}
            await ReadManualPage(tab,job,reply);return;
        }
        if(job.Op=="select"){
            // Agent selection is a logical target, never a global WPF focus change.
            await EnsurePublicTab(tab);
            if(stopping||tab.State=="failed"){reply["error"]="tab_not_ready";return;}
            agentSelections[job.Actor]=tab.Id;
            reply["ok"]=true;reply["state"]=tab.State;reply["agent_selected_tab"]=tab.Id;return;
        }
        if(job.Op=="close"){
            if(tab.State=="loading"){reply["error"]="tab_busy";return;}
            string prior=authority.SelectedId;
            publicAgentTabs.Remove(tab.Key);
            if(prior==tab.Id)authority.SelectedId=publicAgentTabs.Values.Where(t=>t.Workspace==authority.Id).Select(t=>t.Id).FirstOrDefault();
            try{SaveWorkspaceTabs();}
            catch{publicAgentTabs.Add(tab.Key,tab);authority.SelectedId=prior;reply["error"]="save_failed";return;}
            if(tab.View!=null)tab.View.Dispose();
            display.Children.Remove(tab.Frame);
            if(activeWorkspace==authority.Id){
                if(prior==tab.Id){
                    var selectedTab=publicAgentTabs.Values.FirstOrDefault(t=>t.Workspace==authority.Id&&t.Id==authority.SelectedId);
                    if(selectedTab!=null)ShowPublicAgentTab(selectedTab);else FocusWorkspace(authority);
                }else RenderWorkspaceTabs();
            }
            reply["ok"]=true;reply["closed"]=true;return;
        }
        if(tab.State=="restored")await EnsurePublicTab(tab);
        if(tab.State!="loaded"){reply["error"]="tab_not_ready";return;}
        var core=tab.View.CoreWebView2;
        if(core==null||!String.Equals(core.Source,tab.Url,StringComparison.Ordinal)||
           !core.Profile.IsInPrivateModeEnabled||core.Profile.ProfileName!=AgentProfile(tab.Url,tab.Workspace)){
            reply["error"]="profile_or_origin_mismatch";return;
        }
        // The deterministic delay exists ONLY in the explicit loopback test mode.
        // It models an outstanding slow task; all four jobs still read real WebView2 DOMs.
        if(agentParallelTest)await Task.Delay(AgentResource(tab.Url)=="fixture-1"?1400:400);
        if(stopping||tab.View.CoreWebView2!=core||core.Source!=tab.Url){
            reply["error"]="tab_changed";return;
        }
        var fetch=core.ExecuteScriptAsync("(()=>{const n=document.querySelector('main')||document.body;return {title:document.title.slice(0,150),text:(n?n.innerText:'').replace(/\\s+/g,' ').slice(0,1800)};})()");
        if(await Task.WhenAny(fetch,Task.Delay(5000))!=fetch){
            // A timed-out WebView2 call may still be pending; never start another on this tab.
            agentQuarantined.Add(job.Key);
            reply["error"]="read_timeout";
            // Observe the outstanding Task so no fault is left unobserved.
            var ignored=fetch.ContinueWith(t=>{var error=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
            return;
        }
        var content=json.Deserialize<Dictionary<string,object>>(await fetch);
        PublicAgentTab current;
        if(stopping||!publicAgentTabs.TryGetValue(job.Key,out current)||!Object.ReferenceEquals(current,tab)||
           tab.View.CoreWebView2!=core||core.Source!=tab.Url||
           core.Profile.ProfileName!=AgentProfile(tab.Url,tab.Workspace)||!core.Profile.IsInPrivateModeEnabled||content==null){
            reply["error"]="tab_changed";return;
        }
        reply["ok"]=true;
        reply["title"]=content.ContainsKey("title")?Convert.ToString(content["title"]):"";
        reply["text"]=content.ContainsKey("text")?Convert.ToString(content["text"]):"";
    }

    [STAThread]
    public static int Main(string[] args)
    {
        if(args.Length==1&&args[0]=="--self-test")
            return WorkingUrlAllowed("telegram:work","https://web.telegram.org/k/")&&
                !WorkingUrlAllowed("telegram:work","tg://resolve?domain=x")&&
                !WorkingUrlAllowed("telegram:work","https://web.telegram.org.fake/k/")&&
                !WorkingUrlAllowed("telegram:work","https://web.telegram.org:8080/k/")&&
                !WorkingUrlAllowed("telegram:work","https://web.telegram.org/a/")&&
                !WorkingUrlAllowed("telegram:work","https://user@web.telegram.org/k/")&&
                WorkingUrlAllowed("vk:work","https://id.vk.com/")&&
                !WorkingUrlAllowed("vk:work","https://web.telegram.org/k/")&&
                AgentPublicAllowed(AgentPublicUrl)&&AgentPublicAllowed("https://example.com/")&&
                PublicTabKey("https://example.com/")!=PublicTabKey(AgentPublicUrl)&&!AgentPublicAllowed("https://example.org/wp-admin/")&&
                !AgentPublicAllowed("https://example.org/?code=secret") ? 0 : 7;
        if(args.Length==0&&!EnsureWebView())return 8;
        if(args.Length==2&&(args[0]=="--readonly-connector"||args[0]=="--background-ui-test"||args[0]=="--owner-visible-acceptance")){
            Console.SetIn(new StreamReader(Console.OpenStandardInput(),new System.Text.UTF8Encoding(false,true)));
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new System.Text.UTF8Encoding(false,true)){AutoFlush=true});
            string candidate=Path.GetFullPath(args[1]).TrimEnd(Path.DirectorySeparatorChar);
            string temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
            if(!String.Equals(Path.GetDirectoryName(candidate),temp,StringComparison.OrdinalIgnoreCase)||
               !Path.GetFileName(candidate).StartsWith("neona-readonly-",StringComparison.Ordinal)||
               !Directory.Exists(candidate)||(File.GetAttributes(candidate)&FileAttributes.ReparsePoint)!=0)return 9;
            foreach(var e in Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k=>k.StartsWith("WEBVIEW2_",StringComparison.OrdinalIgnoreCase)).ToArray())
                Environment.SetEnvironmentVariable(e,null,EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS","--disable-background-networking --disable-component-update --proxy-server=127.0.0.1:1 --proxy-bypass-list=127.0.0.1",EnvironmentVariableTarget.Process);
            bool ownerTest=args[0]=="--owner-visible-acceptance";
            return new NeonaCommunicationHost(candidate,"http://127.0.0.1:18766/",true,!ownerTest,!ownerTest,args[0]=="--background-ui-test",false,ownerTest).Run();
        }
        if(args.Length!=0)return 5;
        using(var mutex=new Mutex(false,"Local\\NeonaBrowserData"))
        {
            try{if(!mutex.WaitOne(0))return 3;}
            catch(AbandonedMutexException){}
            try
            {
                foreach(System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables())
                    if(((string)e.Key).StartsWith("WEBVIEW2_",StringComparison.OrdinalIgnoreCase))
                        Environment.SetEnvironmentVariable((string)e.Key,null,EnvironmentVariableTarget.Process);
                var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if(String.IsNullOrEmpty(local)||!Directory.Exists(local)||(File.GetAttributes(local)&FileAttributes.ReparsePoint)!=0)
                    throw new InvalidOperationException();
                var root=Path.Combine(local,"NeonaBrowserData");
                Directory.CreateDirectory(root);
                if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException();
                return new NeonaCommunicationHost(root,"http://127.0.0.1:1/",true).Run();
            }
            catch{MessageBox.Show("Не удалось запустить Neona Browser. Данные рабочих браузеров не изменены.","Neona Browser");return 4;}
            finally{mutex.ReleaseMutex();}
        }
    }

    public int Run()
    {
        TracePhase("build_begin");Build();TracePhase("build_end");
        if(readonlyConnector){
            window.Closed+=(o,e)=>Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
            TracePhase("window_show_begin");window.Show();TracePhase("window_show_return");Dispatcher.Run();TracePhase("dispatcher_exit");
        }else window.ShowDialog();
        if(!shutdownDisposalCompleted || shutdownDisposeFailures!=0)return 2;
        return ready ? 0 : 1;
    }
}
