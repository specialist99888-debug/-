// Capture runs out of process. Only the child's anonymous pipes are used.
// Never open a device on manual launch, device selection or an expired request.
#define NOMINMAX
#include <windows.h>
#include <atomic>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <algorithm>
#ifndef RESIN_SYNTHETIC
#include <mmdeviceapi.h>
#include <audioclient.h>
#include <functiondiscoverykeys_devpkey.h>
#include <wrl/client.h>
using Microsoft::WRL::ComPtr;
#endif

namespace {
constexpr int frameSamples=320;
constexpr int unavailable=11, denied=12, failed=13, timedOut=14;
HANDLE input,output;
ULONGLONG born;
std::atomic<bool> stop{false};
std::atomic<ULONGLONG> progress{0};
#ifdef RESIN_LOCAL_CHECK
constexpr bool counting=true;
int frames=0;
ULONGLONG first=0;
#else
constexpr bool counting=false;
#endif

// The parent must still want the microphone. This thread never enters COM.
// A stuck driver, a closed pipe or a frozen/terminated parent cannot keep
// the capture device open indefinitely, even if Stop or Release itself hangs.
DWORD WINAPI guard(void*) {
    ULONGLONG beat=born;
    for(;;) {
        const auto now=GetTickCount64();
        DWORD pending=0;
        if(!PeekNamedPipe(input,nullptr,0,nullptr,&pending,nullptr))stop=true;
        while(pending) {
            unsigned char keys[32];DWORD got=0;
            if(!ReadFile(input,keys,std::min<DWORD>(sizeof keys,pending),&got,nullptr)||!got) {stop=true;break;}
            for(DWORD i=0;i<got;++i) {
                if(keys[i]=='+')beat=now;
                else stop=true;
            }
            pending-=got;
        }
        if(stop||now-beat>1100) {
            stop=true;
            Sleep(100);
            TerminateProcess(GetCurrentProcess(),0);
            return 0;
        }
        if((counting&&now-born>=3750)||now-progress.load()>2700)
            TerminateProcess(GetCurrentProcess(),timedOut);
        Sleep(8);
    }
}
bool send(const void* bytes,DWORD count) {
    DWORD written=0;
    return !stop&&WriteFile(output,bytes,count,&written,nullptr)&&written==count;
}
bool deliver(const int16_t* block) {
    progress=GetTickCount64();
#ifdef RESIN_LOCAL_CHECK
    (void)block;
    if(!frames++)first=progress.load()-born;
    return frames<100;
#else
    return send(block,frameSamples*sizeof(int16_t));
#endif
}

#ifdef RESIN_SYNTHETIC
// No capture APIs are compiled into the automation driver.
int simulate(const char* mode) {
    if(!strcmp(mode,"--denied"))return denied;
    if(!strcmp(mode,"--stall"))Sleep(INFINITE);
    if(!strcmp(mode,"--list"))return send("0102030405060708Test input",26)?0:failed;
    if(!strcmp(mode,"--truncated")){send("x",1);return failed;}
    if(strcmp(mode,"--tone")&&strcmp(mode,"--drop"))return failed;
    int16_t block[frameSamples]{};
    for(int i=0;i<frameSamples;i++)block[i]=static_cast<int16_t>((i%80<40?1:-1)*6300);
    for(unsigned i=0;!stop;++i) {
        if(i==6&&!strcmp(mode,"--drop"))Sleep(INFINITE);
        if(!deliver(block))break;
        const auto now=GetTickCount64(),due=born+(i+1)*20ull;
        if(due>now)Sleep(static_cast<DWORD>(due-now));
    }
    return 0;
}
#else
int error(HRESULT hr) {return hr==E_ACCESSDENIED?denied:failed;}

// Use an opaque selector so reordering or unplugging never redirects speech
// to the wrong input. ID zero follows the Windows default recording device.
uint64_t selector(IMMDevice* device) {
    LPWSTR id=nullptr;
    if(FAILED(device->GetId(&id)))return 0;
    uint64_t value=14695981039346656037ull;
    for(auto p=id;*p;++p)value=(value^*p)*1099511628211ull;
    CoTaskMemFree(id);
    return value;
}
int describe(IMMDevice* device,uint64_t key) {
    char reply[1040]{};
    sprintf_s(reply,"%016llx",static_cast<unsigned long long>(key));
    int count=1;
    if(device) {
        ComPtr<IPropertyStore> store;
        if(FAILED(device->OpenPropertyStore(STGM_READ,&store)))return failed;
        PROPVARIANT name{};
        if(SUCCEEDED(store->GetValue(PKEY_Device_FriendlyName,&name))&&name.vt==VT_LPWSTR&&name.pwszVal)
            count=WideCharToMultiByte(CP_UTF8,0,name.pwszVal,-1,reply+16,1024,nullptr,nullptr);
        PropVariantClear(&name);
        if(count<2)return failed;
    }
    return send(reply,static_cast<DWORD>(15+count))?0:failed;
}
int capture(IMMDevice* device) {
    if(stop)return 0;
    ComPtr<IAudioClient> client;
    HRESULT hr=device->Activate(__uuidof(IAudioClient),CLSCTX_ALL,nullptr,&client);
    if(FAILED(hr))return error(hr);
    WAVEFORMATEX fmt={WAVE_FORMAT_PCM,1,16000,32000,2,16,0};
    constexpr DWORD flags=AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM|AUDCLNT_STREAMFLAGS_SRC_DEFAULT_QUALITY;
    if(stop)return 0;
    hr=client->Initialize(AUDCLNT_SHAREMODE_SHARED,flags,800000,0,&fmt,nullptr);
    if(FAILED(hr))return error(hr);
    ComPtr<IAudioCaptureClient> reader;
    hr=client->GetService(IID_PPV_ARGS(&reader));
    if(FAILED(hr))return error(hr);
    if(stop)return 0;
    hr=client->Start();
    if(FAILED(hr))return error(hr);
    int16_t block[frameSamples]{};
    UINT32 filled=0;
    bool running=true;
    while(running&&!stop) {
        UINT32 size=0;
        hr=reader->GetNextPacketSize(&size);
        if(FAILED(hr))break;
        if(!size){Sleep(4);continue;}
        BYTE* data=nullptr;
        DWORD state=0;
        hr=reader->GetBuffer(&data,&size,&state,nullptr,nullptr);
        if(FAILED(hr))break;
        if(hr==AUDCLNT_S_BUFFER_EMPTY)continue;
        if(state&AUDCLNT_BUFFERFLAGS_DATA_DISCONTINUITY)filled=0;
        for(UINT32 i=0;i<size&&!stop;) {
            const UINT32 n=std::min<UINT32>(frameSamples-filled,size-i);
#ifndef RESIN_LOCAL_CHECK
            if(!data||(state&AUDCLNT_BUFFERFLAGS_SILENT))std::memset(block+filled,0,n*2);
            else std::memcpy(block+filled,data+i*2,n*2);
#endif
            filled+=n;i+=n;
            if(filled==frameSamples) {
                running=deliver(block);
                SecureZeroMemory(block,sizeof block);filled=0;
                if(!running)break;
            }
        }
        hr=reader->ReleaseBuffer(size);
        if(FAILED(hr))break;
    }
    SecureZeroMemory(block,sizeof block);
    client->Stop();
    return FAILED(hr)?error(hr):0;
}
int run(bool next,uint64_t key) {
    ComPtr<IMMDeviceEnumerator> devices;
    HRESULT hr=CoCreateInstance(__uuidof(MMDeviceEnumerator),nullptr,CLSCTX_ALL,IID_PPV_ARGS(&devices));
    if(FAILED(hr))return error(hr);
    if(!next&&!key) {
        ComPtr<IMMDevice> device;
        hr=devices->GetDefaultAudioEndpoint(eCapture,eConsole,&device);
        return FAILED(hr)?(hr==E_ACCESSDENIED?denied:unavailable):capture(device.Get());
    }
    ComPtr<IMMDeviceCollection> all;
    if(FAILED(devices->EnumAudioEndpoints(eCapture,DEVICE_STATE_ACTIVE,&all)))return unavailable;
    UINT count=0;
    if(FAILED(all->GetCount(&count))||!count)return unavailable;
    bool selectNext=!key;
    for(UINT i=0;i<count&&!stop;++i) {
        ComPtr<IMMDevice> device;
        if(FAILED(all->Item(i,&device)))continue;
        const uint64_t id=selector(device.Get());
        if(!id)continue;
        if(next&&selectNext)return describe(device.Get(),id);
        if(id==key) {
            if(!next)return capture(device.Get());
            selectNext=true;
        }
    }
    return next?describe(nullptr,0):unavailable;
}
#endif
}
int main(int argc,char** argv) {
    born=GetTickCount64();progress=born;
    input=GetStdHandle(STD_INPUT_HANDLE);output=GetStdHandle(STD_OUTPUT_HANDLE);
    if(GetFileType(input)!=FILE_TYPE_PIPE||GetFileType(output)!=FILE_TYPE_PIPE)return 2;
    HANDLE watcher=CreateThread(nullptr,0,guard,nullptr,CREATE_SUSPENDED,nullptr);
    if(!watcher)return 2;
    // Do not open a device if the press ended before the process was ready.
    DWORD pending=0;
    while(GetTickCount64()-born<900&&PeekNamedPipe(input,nullptr,0,nullptr,&pending,nullptr)&&!pending)Sleep(3);
    char key=0;DWORD got=0;
    if(!pending||!ReadFile(input,&key,1,&got,nullptr)||got!=1||key!='!')return 2;
    if(ResumeThread(watcher)==DWORD(-1))return 2;
    CloseHandle(watcher);
#ifdef RESIN_SYNTHETIC
    return argc==2?simulate(argv[1]):2;
#else
#ifdef RESIN_LOCAL_CHECK
    if(argc!=2||strcmp(argv[1],"--check"))return 2;
    const bool next=false;
    const uint64_t device=0;
#else
    if(argc!=3||strlen(argv[2])!=16||strspn(argv[2],"0123456789abcdef")!=16)return 2;
    const bool next=!strcmp(argv[1],"--next");
    if(!next&&strcmp(argv[1],"--capture"))return 2;
    const uint64_t device=_strtoui64(argv[2],nullptr,16);
#endif
    if(FAILED(CoInitializeEx(nullptr,COINIT_MULTITHREADED)))return failed;
    const int result=run(next,device);
    CoUninitialize();
#ifdef RESIN_LOCAL_CHECK
    char report[90]{};
    const int n=sprintf_s(report,"frames=%d first_ms=%llu elapsed_ms=%llu",frames,first,GetTickCount64()-born);
    send(report,static_cast<DWORD>(n));
#endif
    return result;
#endif
}
