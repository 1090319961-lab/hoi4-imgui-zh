#define NOMINMAX
#include <windows.h>
#include <gdiplus.h>
#include "imgui.h"
#include "imgui_internal.h"
#include <iostream>
#include <fstream>
#include <algorithm>
#include <iomanip>
#include <string>
#include <set>
#include <map>
#include <cmath>
#include <vector>
#include <cstdint>
#include <stdexcept>
using namespace std;
static constexpr int W=1176,H=468;
static constexpr ImWchar ranges[]={0x20,0xff,0x2000,0x206f,0x2100,0x22ff,0x2500,0x25ff,0x3000,0x30ff,0x4e00,0x9fff,0xff01,0xffef,0};
static map<int,string> labels;
static set<unsigned> codepoints;
static unsigned char* atlas;
static int tw,th;
static vector<unsigned> pixels(W*H,0xff0e1825);
static const char * tr(int i){return labels.at(i).c_str();}
static void add_text(const string& s){
    for(const char* p=s.c_str();*p;){
        unsigned c=0;int n=ImTextCharFromUtf8(&c,p,nullptr);
        if(!n||c==0xfffd)throw runtime_error("Invalid UTF-8");
        if(c>0x20)codepoints.insert(c);
        p+=n;
    }
}
static void read_catalog(const string& path){
    ifstream in(path); if(!in)throw runtime_error("Catalog not found");
    string line;
    while(getline(in,line)){
        if(line.size()>=3&&line.substr(0,3)=="\xef\xbb\xbf")line.erase(0,3);
        size_t n=line.find(' ');if(n==string::npos)continue;
        int k=stoi(line.substr(0,n));
        string v=line.substr(n+1);for(size_t i=0;(i=v.find("\\n",i))!=string::npos;){v.replace(i,2,"\n");i++;}
        add_text(v); labels[k]=v;
    }
}
// Half-open triangle rasterization at pixel centers using the actual alpha texture.
static float edge(ImVec2 a,ImVec2 b,float x,float y){return (b.x-a.x)*(y-a.y)-(b.y-a.y)*(x-a.x);}
static bool inside(float w,ImVec2 a,ImVec2 b){return w>0||(w==0&&(b.y<a.y||(b.y==a.y&&b.x>a.x)));}
static void triangle(ImDrawVert a,ImDrawVert b,ImDrawVert c,ImVec4 clip){
    float area=edge(a.pos,b.pos,c.pos.x,c.pos.y); if(area==0)return;
    if(area<0){swap(b,c);area=-area;}
    int x0=max({0,(int)clip.x,(int)floor(min({a.pos.x,b.pos.x,c.pos.x}))});
    int y0=max({0,(int)clip.y,(int)floor(min({a.pos.y,b.pos.y,c.pos.y}))});
    int x1=min({W,(int)clip.z,(int)ceil(max({a.pos.x,b.pos.x,c.pos.x}))});
    int y1=min({H,(int)clip.w,(int)ceil(max({a.pos.y,b.pos.y,c.pos.y}))});
    for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
        float l=edge(b.pos,c.pos,x+.5f,y+.5f),m=edge(c.pos,a.pos,x+.5f,y+.5f),n=edge(a.pos,b.pos,x+.5f,y+.5f);
        if(!inside(l,b.pos,c.pos)||!inside(m,c.pos,a.pos)||!inside(n,a.pos,b.pos))continue;
        l/=area;m/=area;n/=area;
        int u=clamp((int)(tw*(l*a.uv.x+m*b.uv.x+n*c.uv.x)),0,tw-1);
        int v=clamp((int)(th*(l*a.uv.y+m*b.uv.y+n*c.uv.y)),0,th-1);
        auto ch=[&](int i){return l*((a.col>>i)&255)+m*((b.col>>i)&255)+n*((c.col>>i)&255);};
        float alpha=ch(24)*atlas[v*tw+u]/65025.f;
        unsigned &dst=pixels[y*W+x],val=0xff000000u;
        for(int i=0;i<=16;i+=8)val|=(unsigned)clamp((int)round(ch(16-i)*alpha+((dst>>i)&255)*(1-alpha)),0,255)<<i;
        dst=val;
    }
}
static void save_png(const string& name){
    auto data=ImGui::GetDrawData();
    for(int l=0;l<data->CmdListsCount;l++){
        const ImDrawList* dl=data->CmdLists[l];
        for(auto& cmd:dl->CmdBuffer){
            if(cmd.UserCallback)throw runtime_error("Unsupported callback");
            auto v=[&](unsigned i){return dl->VtxBuffer[cmd.VtxOffset+dl->IdxBuffer[cmd.IdxOffset+i]];};
            for(unsigned i=0;i<cmd.ElemCount;i+=3)triangle(v(i),v(i+1),v(i+2),cmd.ClipRect);
        }
    }
    Gdiplus::GdiplusStartupInput info;ULONG_PTR token;
    if(Gdiplus::GdiplusStartup(&token,&info,nullptr)!=Gdiplus::Ok)throw runtime_error("GDI+ startup failed");
    {
        const CLSID png={0x557cf406,0x1a04,0x11d3,{0x9a,0x73,0,0,0xf8,0x1e,0xf3,0x2e}};
        Gdiplus::Bitmap bmp(W,H,4*W,PixelFormat32bppARGB,(BYTE*)pixels.data());
        wstring fname(name.begin(),name.end());
        if(bmp.Save(fname.c_str(),&png,nullptr)!=Gdiplus::Ok)throw runtime_error("Cannot save PNG");
    }
    Gdiplus::GdiplusShutdown(token);
}
static void style(){
    ImGui::StyleColorsDark();ImGuiStyle& s=ImGui::GetStyle();
    s.WindowPadding={16,14};s.FramePadding={8,6};s.ItemSpacing={9,11};
    s.CellPadding={4,5};s.WindowRounding=6;s.FrameRounding=3;s.WindowTitleAlign={0.04,0.5};
    s.Colors[ImGuiCol_Text]={.91,.94,.99,1};
    s.Colors[ImGuiCol_WindowBg]={.09,.14,.21,1};
    s.Colors[ImGuiCol_Border]={.23,.35,.47,1};
    s.Colors[ImGuiCol_TitleBg]=s.Colors[ImGuiCol_TitleBgActive]={.15,.27,.4,1};
    s.Colors[ImGuiCol_Header]={.15,.25,.36,1};
    s.Colors[ImGuiCol_Button]={.13,.32,.45,1};
    s.Colors[ImGuiCol_CheckMark]={.4,.95,.84,1};
    s.Colors[ImGuiCol_TabActive]=s.Colors[ImGuiCol_TabUnfocusedActive]={.09,.40,.42,1};
}
static ImVec2 toggle,button,tab;
static bool enabled=false,started=false,script=false,checked=false;
static ImVec2 center(){auto a=ImGui::GetItemRectMin(),b=ImGui::GetItemRectMax();return {(a.x+b.x)*.5f,(a.y+b.y)*.5f};}
static void panel(int col,int title){
    ImGui::SetNextWindowPos({float(24+382*col),78});
    ImGui::SetNextWindowSize({364,284});
    ImGui::Begin(tr(title),nullptr,ImGuiWindowFlags_NoResize|ImGuiWindowFlags_NoMove|ImGuiWindowFlags_NoSavedSettings);
}
static void render(ImVec2 mouse={-100,-100},bool down=false){
    auto& io=ImGui::GetIO();io.MousePos=mouse;io.MouseDown[0]=down;
    ImGui::NewFrame();
    auto bg=ImGui::GetBackgroundDrawList();
    const unsigned mint=IM_COL32(94,219,198,255),sub=IM_COL32(165,192,218,255);
    bg->AddText({24,19},mint,"离线渲染验证    /    Dear ImGui 1.89.9");
    bg->AddText({24,46},sub,"使用本地化词条与示例数据绘制，非游戏内截图。");
    char buf[160];snprintf(buf,sizeof(buf),"SimHei   18 px     |     %d × %d     |     %d 个字形",tw,th,io.Fonts->Fonts[0]->Glyphs.Size);
    bg->AddText({W-24-ImGui::CalcTextSize(buf).x,30},sub,buf);
    panel(0,645);
    if(ImGui::BeginTabBar("##tabs")){
        if(ImGui::BeginTabItem(tr(647))){ImGui::TextUnformatted(tr(657));ImGui::EndTabItem();}
        bool active=ImGui::BeginTabItem(tr(648));tab=center();script=active;
        if(active){
            ImGui::Spacing();ImGui::TextUnformatted(tr(started?649:651));
            if(ImGui::Button(tr(started?650:653),{112,32}))started=!started;button=center();
            ImGui::Separator();ImGui::TextUnformatted(tr(661));
            ImGui::TextDisabled("%s",tr(663));
            ImGui::EndTabItem();
        }
        ImGui::EndTabBar();
    }
    ImGui::End();
    panel(1,146);
    ImGui::CollapsingHeader(tr(147));ImGui::CollapsingHeader(tr(148));
    if(ImGui::CollapsingHeader(tr(150),ImGuiTreeNodeFlags_DefaultOpen)){
        if(ImGui::Checkbox(tr(166),&enabled))checked=true;
        toggle=center();ImGui::Button(tr(168));
    }
    ImGui::End();
    panel(2,368);
    ImGui::Text(tr(369),"示例国家");
    ImGui::Separator();
    if(ImGui::BeginTable("##sample",3,ImGuiTableFlags_RowBg|ImGuiTableFlags_SizingStretchProp)){
        const char* names[]={"张明","王晓华","李文"}; for(int i=0;i<3;i++){
            ImGui::TableNextRow();ImGui::TableNextColumn();ImGui::TextUnformatted(names[i]);
            ImGui::TableNextColumn();ImGui::TextUnformatted(tr(370+i));
            ImGui::TableNextColumn();ImGui::TextUnformatted(tr(i==0?374:375));
        }
        ImGui::EndTable();
    }
    ImGui::Spacing();ImGui::Button(tr(377));ImGui::SameLine();ImGui::Button(tr(378));
    ImGui::End();
    bg->AddLine({24,386},{W-24,386},IM_COL32(60,80,105,255));
    bg->AddText({24,408},mint,"混排样例");
    bg->AddText({124,408},IM_COL32(224,237,249,255),"编号 0123456789  /  AI 战区  /  帧耗时 16.67 ms  /  进度 98.5%  /  中文标点，“引号”与省略号…");
    ImGui::Render();
}
static void click(ImVec2 p){render(p);render(p,true);render(p,false);render();render();}
static bool ink(const ImFontGlyph& g){
    for(int y=(int)round(g.V0*th);y<(int)round(g.V1*th);y++)
        for(int x=(int)round(g.U0*tw);x<(int)round(g.U1*tw);x++)
            if(x>=0&&y>=0&&x<tw&&y<th&&atlas[y*tw+x])return true;
    return false;
}
int main(int argc,char**argv){
    if(argc<4){cerr<<"fontcheck.exe input.ttf|input.b85 preview.png catalog.txt [catalog2.txt ...]\n";return 1;}
    for(int i=3;i<argc;i++)read_catalog(argv[i]);
    string filename=argv[1];ifstream file(filename,ios::binary);
    string bytes((istreambuf_iterator<char>(file)),{});
    if(bytes.empty())throw runtime_error("Font input empty");
    bool packed=filename.size()>=4&&filename.substr(filename.size()-4)==".b85";
    if(packed){while(!bytes.empty()&&bytes.back()==0)bytes.pop_back();if(bytes.size()%5)throw runtime_error("Invalid Base85 length");}
    cout<<"Dear ImGui "<<IMGUI_VERSION<<", input="<<(packed?"stb Base85":"TTF")<<", bytes="<<bytes.size()<<", labels="<<labels.size()<<", unique non-space characters="<<codepoints.size()<<endl;
    cout<<"Ranges: 0020-00FF 2000-206F 2100-22FF 2500-25FF 3000-30FF 4E00-9FFF FF01-FFEF; oversampling=1x1, PixelSnapH=true\n";
    int fail=0;
    for(int size:{13,16,18}){
        ImGui::CreateContext();auto& io=ImGui::GetIO();io.IniFilename=nullptr;io.LogFilename=nullptr;io.DisplaySize={W,H};
        ImFontConfig cfg;cfg.OversampleH=cfg.OversampleV=1;cfg.PixelSnapH=true;cfg.EllipsisChar=0x85;cfg.GlyphOffset.y=1;
        ImFont* font;
        if(packed)font=io.Fonts->AddFontFromMemoryCompressedBase85TTF(bytes.c_str(),(float)size,&cfg,ranges);
        else{cfg.FontDataOwnedByAtlas=false;font=io.Fonts->AddFontFromMemoryTTF(bytes.data(),(int)bytes.size(),(float)size,&cfg,ranges);}
        if(!font||!io.Fonts->Build())throw runtime_error("Build failed");
        io.Fonts->GetTexDataAsAlpha8(&atlas,&tw,&th);
        unsigned miss=0,blank=0;
        for(unsigned cp:codepoints){
            auto glyph=cp<=65535?font->FindGlyphNoFallback((ImWchar)cp):nullptr;
            if(!glyph||!glyph->Visible||!ink(*glyph)){
                cout<<(glyph?"Blank":"Missing")<<" U+"<<hex<<uppercase<<cp<<dec<<endl;if(!glyph)miss++;else blank++;
            }
        }
        unsigned char* rgba;int w,h;io.Fonts->GetTexDataAsRGBA32(&rgba,&w,&h);
        if(!rgba||w!=tw||h!=th)throw runtime_error("RGBA32 build failed");
        uint64_t hash=14695981039346656037ull;
        for(int i=0;i<w*h;i++)hash=(hash^atlas[i])*1099511628211ull;
        cout<<size<<" px: "<<tw<<"x"<<th<<" RGBA32 "<<tw*th*4./1048576<<" MiB; glyphs="<<font->Glyphs.Size<<", missing="<<miss<<", blank="<<blank<<", alpha FNV1a64="<<hex<<hash<<dec<<endl;
        fail+=miss+blank;
        if(size==18){style();render();render();render();click(tab);if(!script)throw runtime_error("Tab switch failed");click(button);if(!started)throw runtime_error("Start failed");click(button);if(started)throw runtime_error("Stop failed");click(toggle);if(!enabled||!checked)throw runtime_error("Checkbox failed");render();save_png(argv[2]);cout<<"Offline simulated click tests: script tab, start/stop button, checkbox PASS\n";}
        ImGui::DestroyContext();
    }
    return fail?2:0;
}
