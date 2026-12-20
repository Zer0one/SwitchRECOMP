/* Optional Art of Balance music bridge for the local build.
   The portable runtime decodes hwopus packets but its REV4 mix has
   silent music channels. Match the user's existing INI volume.
   Stream one 20 ms packet at a time into the normal 48 kHz mix.
   The 8 bytes before the Switch Opus header are the game's loop range. */
#ifndef SWR_NO_OPUS
#include "opus.h"
static PMutex music_lock;
static int music_ready, music_gain;
void music_volume(const char* v){
    double f=strtod(v,NULL);
    __atomic_store_n(&music_gain, f>=0 && f<=1 ? (int)(f*10000+.5) : 0,__ATOMIC_RELAXED);
}
typedef struct {
    OpusDecoder* dec;
    u8 *bytes;
    u32 len, next, pos, loop, end, skip, index, available;
    char name[64];
    float pcm[960*2];
} Track;
static Track music;
static void track_close(Track* t){
    if(t->dec) opus_decoder_destroy(t->dec);
    free(t->bytes); memset(t,0,sizeof *t);
}
void music_notice(const char *path,FILE *fp,u64 size){
    if(!music_ready || !__atomic_load_n(&music_gain,__ATOMIC_RELAXED) || !fp ||
       size<57 || size>(4u<<20) || strncmp(path,"/audio/",7)) return;
    const char* name=path+7;
    size_t n=strlen(name);
    if(n<6 || n>=sizeof music.name || strcmp(name+n-5,".opus"))return;
    pm_lock(&music_lock);
    int same=music.dec && !strcmp(music.name,name);
    pm_unlock(&music_lock);
    if(same)return;
    Track t={0};
    t.len=(u32)size; t.bytes=malloc(t.len);
    if(!t.bytes)return;
    u8* b=t.bytes;
    if(plat_pread(fp,b,t.len,0)!=(int)t.len || rd32(b+8)!=0x80000001 || b[17]!=2 ||
       rd32(b+20)!=48000 || rd32(b+24)!=32 || rd32(b+40)!=0x80000004 ||
       rd32(b+44)!=t.len-48){free(b);return;}
    t.next=48; t.skip=rd32(b+36); t.loop=rd32(b); t.end=rd32(b+4);
    if(t.skip>=960 || (t.end && t.loop>=t.end)){free(b);return;}
    int err;
    t.dec=opus_decoder_create(48000,2,&err);
    if(!t.dec){free(b);return;}
    memcpy(t.name,name,n+1);
    pm_lock(&music_lock);
    track_close(&music); music=t;
    pm_unlock(&music_lock);
    LOG("Music: %s, loop %u..%u\n",name,t.loop,t.end);
}
static int track_packet(Track* t){
    if(t->len-t->next<9)return 0;
    const u8* p=t->bytes+t->next;
    u32 n=((u32)p[0]<<24)|((u32)p[1]<<16)|((u32)p[2]<<8)|p[3];
    if(!n || n>t->len-t->next-8 || n>1275)return 0;
    int count=opus_decode_float(t->dec,p+8,n,t->pcm,960,0);
    if(count!=960)return 0;
    t->next+=8+n;
    t->available=960;t->index=0;
    return 1;
}
static void track_mix(float* out,unsigned frames){
    float gain=__atomic_load_n(&music_gain,__ATOMIC_RELAXED)/10000.f;
    if(!gain)return;
    pm_lock(&music_lock);
    Track* t=&music;
    for(unsigned i=0;t->dec && i<frames;){
        if(t->end && t->pos==t->end){
            t->next=48; t->available=t->index=0; t->pos=t->loop;
            t->skip=rd32(t->bytes+36)+t->loop;
            opus_decoder_ctl(t->dec,OPUS_RESET_STATE);
        }
        if(t->index==t->available && !track_packet(t)){track_close(t);break;}
        u32 n=t->available-t->index;
        if(t->skip){if(n>t->skip)n=t->skip;t->skip-=n;t->index+=n;continue;}
        if(n>frames-i)n=frames-i;
        if(t->end && n>t->end-t->pos)n=t->end-t->pos;
        for(u32 j=0;j<2*n;j++)out[i*2+j]+=gain*t->pcm[t->index*2+j];
        i+=n;t->index+=n;t->pos+=n;
    }
    pm_unlock(&music_lock);
}
#endif
