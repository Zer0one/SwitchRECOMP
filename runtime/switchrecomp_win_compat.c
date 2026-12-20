#if defined(_WIN32) && defined(__x86_64__)
/* The bundled Windows Opus archive uses the MSVC stack probe and floating
   point marker names. llvm-mingw provides the equivalent probe as
   ___chkstk_ms, so alias the MSVC spelling used by that archive. */
int _fltused = 0;
__asm__(".globl __chkstk\n__chkstk:\n jmp ___chkstk_ms");
#endif
