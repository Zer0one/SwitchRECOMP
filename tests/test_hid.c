/* Exercise the guest-visible HID histories without a game or an input device. */
#include <assert.h>
#include "svc_hid.c"

int g_opt_docked;
static u8 memory[HS_HidSharedMemory];
static KShmem shm;
u8* kshmem_ptr(KShmem* s){ assert(s==&shm); return memory; }
void kevent_signal(KEvent* e){ e->signaled=1; }
void logf_(int level, const char* fmt, ...){ (void)level; (void)fmt; }

static u32 read32(const u8* p){ u32 v; memcpy(&v,p,sizeof v); return v; }
static u64 read64(const u8* p){ u64 v; memcpy(&v,p,sizeof v); return v; }
static void check(int docked, u32 styles, int no1, int handheld, u32 expected){
  g_opt_docked=docked; g_style_supported=styles;
  g_allow_no1=no1; g_allow_handheld=handheld;
  pad_setup();
  if(expected) assert(hid_player_id()==(expected==PAD_HANDHELD?0x20u:0u));
  for(int tick=0;tick<20;tick++){
    g_pad.buttons=tick%2?0xc0:1; g_pad.lx=tick+80;
    hid_update();
    int connected=0;
    for(int id=0;id<10;id++){
      u8* entry=memory+HO_HidSharedMemory_npad+id*HS_HidNpadSharedMemoryEntry;
      u32 style=id==(expected==PAD_HANDHELD?8:0)?expected:0;
      assert(read32(entry+HO_HidNpadInternalState_style_set)==style);
      assert(!!read32(entry+HO_HidNpadInternalState_device_type)==!!style);
      static const u32 offsets[]={HO_HidNpadInternalState_full_key_lifo,
        HO_HidNpadInternalState_handheld_lifo,HO_HidNpadInternalState_joy_dual_lifo};
      for(int k=0;k<3;k++){
        u8* lifo=entry+offsets[k];
        if(!read64(lifo+0x18)) continue;
        u8* sample=lifo+0x20+read64(lifo+0x10)*HS_HidNpadCommonStateAtomicStorage+8;
        int active=style==(1u<<k);
        assert(read64(sample)==g_samp);
        assert(read32(sample+HO_HidNpadCommonState_attributes)==(u32)active);
        assert(read64(sample+HO_HidNpadCommonState_buttons)==(active?g_pad.buttons:0));
        assert(read32(sample+HO_HidNpadCommonState_analog_stick_l)==(active?(u32)g_pad.lx:0));
        connected+=active;
      }
    }
    assert(connected==!!expected);
  }
}
int main(void){
  g_hid_shm=&shm;
  check(0,7,1,1,PAD_HANDHELD);
  check(1,7,1,1,PAD_PRO);
  check(0,7,1,0,PAD_PRO);
  check(0,4,1,1,PAD_DUAL);
  check(1,6,1,1,PAD_DUAL);
  check(0,7,0,1,PAD_HANDHELD);
  check(0,0,1,1,0);
  check(0,7,1,1,PAD_HANDHELD);
  puts("PASS: one PadState owner, inactive histories disconnected, style changes and ring wrap");
}
