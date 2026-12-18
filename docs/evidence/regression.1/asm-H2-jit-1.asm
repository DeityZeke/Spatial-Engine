; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rbp based frame
; fully interruptible
; No PGO data
; 7 inlinees with PGO data; 71 single block inlinees; 8 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       push     r15
       push     r14
       push     r13
       push     r12
       push     rdi
       push     rsi
       push     rbx
       sub      rsp, 296
       lea      rbp, [rsp+0x160]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu32 zmmword ptr [rbp-0xF0], zmm4
       vmovdqu32 zmmword ptr [rbp-0xB0], zmm4
       vmovdqu  ymmword ptr [rbp-0x70], ymm4
       mov      rbx, rcx

G_M000_IG02:                ;; offset=0x003B
       mov      rsi, gword ptr [rbx+0x10]
       mov      ecx, dword ptr [rsi+0x14]
       xor      edi, edi
       align    [0 bytes for IG03]

G_M000_IG03:                ;; offset=0x0044
       cmp      edi, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG05

G_M000_IG04:                ;; offset=0x0049
       mov      rcx, gword ptr [rsi+0x08]
       cmp      edi, dword ptr [rcx+0x08]
       jae      G_M000_IG93
       mov      eax, edi
       mov      r14, gword ptr [rcx+8*rax+0x10]
       inc      edi
       mov      byte  ptr [r14+0x59], 0
       jmp      SHORT G_M000_IG03

G_M000_IG05:                ;; offset=0x0066
       xor      esi, esi
       jmp      G_M000_IG25

G_M000_IG06:                ;; offset=0x006D
       mov      rdi, gword ptr [rbx+0x88]
       mov      rax, gword ptr [rdi+0x28]
       test     rax, rax
       jne      SHORT G_M000_IG08

G_M000_IG07:                ;; offset=0x007D
       mov      rcx, 0x7FF9E8D53F90
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       lea      rcx, bword ptr [r14+0x08]
       mov      rdx, rdi
       call     CORINFO_HELP_ASSIGN_REF
       lea      rcx, bword ptr [rdi+0x28]
       mov      rdx, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, r14

G_M000_IG08:                ;; offset=0x00AA
       mov      rcx, gword ptr [rax+0x08]
       lea      rdx, [rbp-0xD0]
       mov      dword ptr [rbp-0x3C], esi
       mov      r8d, esi
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.SortedList`2[int,System.ValueTuple`2[SpatialLab.Smoke.Site,double]]:GetValueAtIndex(int):System.ValueTuple`2[SpatialLab.Smoke.Site,double]:this]
       mov      edi, dword ptr [rbp-0xC8]
       mov      dword ptr [rbp-0xF4], edi
       mov      r14d, dword ptr [rbp-0xC4]
       mov      r15d, dword ptr [rbp-0xC0]
       vmovsd   xmm0, qword ptr [rbp-0xD0]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG09
       je       G_M000_IG24

G_M000_IG09:                ;; offset=0x00F4
       mov      r13d, edi
       mov      r12d, r14d
       mov      eax, r15d
       mov      dword ptr [rbp-0xF8], eax
       mov      edx, r13d
       and      edx, -16
       mov      ecx, r12d
       and      ecx, -16
       mov      r8d, eax
       and      r8d, -16
       mov      dword ptr [rbp-0x118], edx
       mov      dword ptr [rbp-0x114], ecx
       mov      dword ptr [rbp-0x110], r8d
       lea      rdx, [rbp-0x118]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      dword ptr [rbp-0x118], r13d
       mov      dword ptr [rbp-0x114], r12d
       mov      r13d, dword ptr [rbp-0xF8]
       mov      dword ptr [rbp-0x110], r13d
       lea      rdx, [rbp-0x118]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       test     rax, rax
       je       SHORT G_M000_IG13
       cmp      byte  ptr [rax+0x55], 0
       jne      SHORT G_M000_IG13

G_M000_IG10:                ;; offset=0x0170
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG12

G_M000_IG11:                ;; offset=0x0176
       mov      rcx, rbx
       mov      rdx, rax
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      dword ptr [rbp-0x118], edi
       mov      dword ptr [rbp-0x114], r14d
       mov      dword ptr [rbp-0x110], r15d
       lea      rdx, [rbp-0x118]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       cmp      dword ptr [rax+0x50], 1
       jg       SHORT G_M000_IG11

G_M000_IG12:                ;; offset=0x01AC
       mov      byte  ptr [rax+0x59], 1

G_M000_IG13:                ;; offset=0x01B0
       cmp      dword ptr [rbx+0x27C], 3
       jne      G_M000_IG24
       mov      r13d, -4

G_M000_IG14:                ;; offset=0x01C3
       mov      r12d, -4
       mov      eax, edi
       add      eax, r13d
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x11C], eax

G_M000_IG15:                ;; offset=0x01DA
       mov      r8d, -4
       mov      r10d, r14d
       add      r10d, r12d
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x120], r10d

G_M000_IG16:                ;; offset=0x01F3
       mov      r9d, eax
       mov      r11d, r10d
       mov      dword ptr [rbp-0x40], r8d
       mov      ecx, r15d
       add      ecx, r8d
       jo       G_M000_IG94
       mov      dword ptr [rbp-0xFC], r9d
       mov      dword ptr [rbp-0x100], r11d
       mov      dword ptr [rbp-0x104], ecx
       mov      edx, r9d
       and      edx, -16
       mov      esi, r11d
       and      esi, -16
       mov      edi, ecx
       and      edi, -16
       mov      dword ptr [rbp-0x118], edx
       mov      dword ptr [rbp-0x114], esi
       mov      dword ptr [rbp-0x110], edi
       lea      rdx, [rbp-0x118]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      esi, dword ptr [rbp-0xFC]
       mov      dword ptr [rbp-0x118], esi
       mov      edi, dword ptr [rbp-0x100]
       mov      dword ptr [rbp-0x114], edi
       mov      eax, dword ptr [rbp-0x104]
       mov      dword ptr [rbp-0x110], eax
       lea      rdx, [rbp-0x118]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       test     rax, rax
       je       SHORT G_M000_IG21

G_M000_IG17:                ;; offset=0x0289
       cmp      byte  ptr [rax+0x55], 0
       jne      SHORT G_M000_IG21

G_M000_IG18:                ;; offset=0x028F
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG20

G_M000_IG19:                ;; offset=0x0295
       mov      rcx, rbx
       mov      rdx, rax
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      dword ptr [rbp-0x118], esi
       mov      dword ptr [rbp-0x114], edi
       mov      eax, dword ptr [rbp-0x104]
       mov      dword ptr [rbp-0x110], eax
       lea      rdx, [rbp-0x118]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       cmp      dword ptr [rax+0x50], 1
       jg       SHORT G_M000_IG19

G_M000_IG20:                ;; offset=0x02CF
       mov      byte  ptr [rax+0x59], 1

G_M000_IG21:                ;; offset=0x02D3
       mov      esi, dword ptr [rbp-0x40]
       add      esi, 4
       cmp      esi, 4
       mov      r8d, esi
       mov      eax, dword ptr [rbp-0x11C]
       mov      r10d, dword ptr [rbp-0x120]
       jle      G_M000_IG16

G_M000_IG22:                ;; offset=0x02F2
       add      r12d, 4
       cmp      r12d, 4
       jle      G_M000_IG15

G_M000_IG23:                ;; offset=0x0300
       add      r13d, 4
       cmp      r13d, 4
       mov      edi, dword ptr [rbp-0xF4]
       jle      G_M000_IG14

G_M000_IG24:                ;; offset=0x0314
       mov      esi, dword ptr [rbp-0x3C]
       add      esi, 1
       jo       G_M000_IG94

G_M000_IG25:                ;; offset=0x0320
       mov      rcx, gword ptr [rbx+0x88]
       cmp      esi, dword ptr [rcx+0x30]
       jl       G_M000_IG06

G_M000_IG26:                ;; offset=0x0330
       cmp      dword ptr [rbx+0x274], 16
       jle      G_M000_IG34

G_M000_IG27:                ;; offset=0x033D
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      ecx, ecx
       xor      r14d, r14d
       jmp      G_M000_IG31
       align    [2 bytes for IG41]

G_M000_IG28:                ;; offset=0x0359
       xor      r13d, r13d

G_M000_IG29:                ;; offset=0x035C
       lea      rcx, bword ptr [r15+0x5C]
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp-0x50]
       mov      r8d, r13d
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       mov      edx, dword ptr [rbp-0x50]
       and      edx, -16
       mov      ecx, dword ptr [rbp-0x4C]
       and      ecx, -16
       mov      eax, dword ptr [rbp-0x48]
       and      eax, -16
       mov      dword ptr [rbp-0x118], edx
       mov      dword ptr [rbp-0x114], ecx
       mov      dword ptr [rbp-0x110], eax
       lea      rdx, [rbp-0x118]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       lea      rdx, [rbp-0x50]
       mov      r8d, r13d
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       mov      edx, dword ptr [rbp-0x50]
       and      edx, -16
       mov      ecx, dword ptr [rbp-0x4C]
       and      ecx, -16
       mov      eax, dword ptr [rbp-0x48]
       and      eax, -16
       mov      dword ptr [rbp-0x118], edx
       mov      dword ptr [rbp-0x114], ecx
       mov      dword ptr [rbp-0x110], eax
       lea      rdx, [rbp-0x118]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       inc      r13d
       cmp      r13d, 3
       jl       G_M000_IG29

G_M000_IG30:                ;; offset=0x03FD
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG88

G_M000_IG31:                ;; offset=0x0406
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG34

G_M000_IG32:                ;; offset=0x040C
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG93
       mov      r9d, r14d
       mov      rcx, gword ptr [rcx+8*r9+0x10]
       mov      r15, rcx
       inc      r14d
       vmovsd   xmm0, qword ptr [r15+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       G_M000_IG28
       jne      G_M000_IG28

G_M000_IG33:                ;; offset=0x0442
       cmp      byte  ptr [r15+0x59], 0
       je       SHORT G_M000_IG30
       jmp      G_M000_IG28

G_M000_IG34:                ;; offset=0x044E
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:PinOpenings():this]
       xor      r15d, r15d
       jmp      SHORT G_M000_IG36

G_M000_IG35:                ;; offset=0x045C
       add      r15d, 1
       jo       G_M000_IG94

G_M000_IG36:                ;; offset=0x0466
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      gword ptr [rbp+0x10], rbx
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG39

G_M000_IG37:                ;; offset=0x047C
       lea      rcx, [rbp-0xD8]
       mov      rax, 0x7FFA95945F50

G_M000_IG38:                ;; offset=0x048D
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rbx, qword ptr [rbp-0xD8]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG89
       mov      r13, rbx
       jmp      SHORT G_M000_IG40

G_M000_IG39:                ;; offset=0x04AB
       xor      r8d, r8d
       xor      r13d, r13d

G_M000_IG40:                ;; offset=0x04B1
       mov      rbx, gword ptr [rbp+0x10]
       mov      rsi, gword ptr [rbx+0x10]
       mov      r8d, dword ptr [rsi+0x14]
       xor      r14d, r14d

G_M000_IG41:                ;; offset=0x04C0
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG45

G_M000_IG42:                ;; offset=0x04C6
       mov      r8, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [r8+0x08]
       jae      G_M000_IG93
       mov      edx, r14d
       mov      r8, gword ptr [r8+8*rdx+0x10]
       mov      r12, r8
       inc      r14d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      r8d, r8d
       mov      qword ptr [r12+0x48], r8

G_M000_IG43:                ;; offset=0x04FF
       mov      qword ptr [r12+0x40], r8

G_M000_IG44:                ;; offset=0x0504
       mov      qword ptr [r12+0x38], r8
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0
       jmp      SHORT G_M000_IG41

G_M000_IG45:                ;; offset=0x0519
       xor      r8d, r8d
       mov      qword ptr [rbx+0x130], r8

G_M000_IG46:                ;; offset=0x0523
       mov      qword ptr [rbx+0x128], r8

G_M000_IG47:                ;; offset=0x052A
       mov      qword ptr [rbx+0x120], r8

G_M000_IG48:                ;; offset=0x0531
       mov      qword ptr [rbx+0x118], r8

G_M000_IG49:                ;; offset=0x0538
       mov      qword ptr [rbx+0x110], r8

G_M000_IG50:                ;; offset=0x053F
       mov      qword ptr [rbx+0x108], r8

G_M000_IG51:                ;; offset=0x0546
       mov      qword ptr [rbx+0x100], r8

G_M000_IG52:                ;; offset=0x054D
       mov      qword ptr [rbx+0xF8], r8
       mov      r8, qword ptr [rbx+0x1C8]
       mov      rdx, gword ptr [rbx+0x28]
       mov      edx, dword ptr [rdx+0x10]
       add      edx, dword ptr [rbx+0x254]
       jo       G_M000_IG94
       movsxd   rdx, edx
       add      r8, rdx
       jo       G_M000_IG94
       mov      qword ptr [rbx+0x1C8], r8
       xor      r8d, r8d
       mov      qword ptr [rbp-0x58], r8
       cmp      dword ptr [rbx+0x250], 1
       je       SHORT G_M000_IG59

G_M000_IG53:                ;; offset=0x0591
       mov      rsi, gword ptr [rbx+0x28]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      SHORT G_M000_IG57

G_M000_IG54:                ;; offset=0x059D
       mov      r8, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [r8+0x08]
       jae      G_M000_IG93
       lea      rdx, [r14+4*r14]

G_M000_IG55:                ;; offset=0x05AF
       vmovdqu  ymm0, ymmword ptr [r8+8*rdx+0x10]
       vmovdqu  ymmword ptr [rbp-0xA8], ymm0
       mov      rcx, qword ptr [r8+8*rdx+0x30]
       mov      qword ptr [rbp-0x88], rcx

G_M000_IG56:                ;; offset=0x05CA
       inc      r14d
       lea      r8, [rbp-0x58]
       lea      rdx, [rbp-0xA8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG88

G_M000_IG57:                ;; offset=0x05EA
       cmp      r14d, dword ptr [rsi+0x10]
       jb       SHORT G_M000_IG54

G_M000_IG58:                ;; offset=0x05F0
       vxorps   ymm0, ymm0, ymm0
       vmovdqu  ymmword ptr [rbp-0xA8], ymm0
       vmovdqu32 xmmword ptr [rbp-0x90], xmm0
       jmp      G_M000_IG62

G_M000_IG59:                ;; offset=0x0608
       mov      rcx, 0x7FF9E8D56658
       call     CORINFO_HELP_NEWSFAST
       mov      r12, rax
       mov      dword ptr [r12+0x18], -2
       mov      rcx, qword ptr GS:[0x0058]
       mov      rcx, qword ptr [rcx+0x40]
       add      rcx, 608
       mov      ecx, dword ptr [rcx+0x10]
       mov      dword ptr [r12+0x1C], ecx
       lea      rcx, bword ptr [r12+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp-0x128], rax

G_M000_IG60:                ;; offset=0x065C
       mov      rcx, gword ptr [rbp-0x128]
       mov      r11, 0x7FF9E8800198
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       SHORT G_M000_IG61
       lea      rdx, [rbp-0x80]
       mov      rcx, gword ptr [rbp-0x128]
       mov      r11, 0x7FF9E88001A0
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       lea      r8, [rbp-0x58]
       lea      rdx, [rbp-0x80]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG60

G_M000_IG61:                ;; offset=0x069F
       mov      rcx, gword ptr [rbp-0x128]
       mov      r11, 0x7FF9E88001A8
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG62:                ;; offset=0x06B3
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG65

G_M000_IG63:                ;; offset=0x06BC
       mov      gword ptr [rbp+0x10], rbx
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 3
       jbe      G_M000_IG93
       add      rsi, 40
       mov      bword ptr [rbp-0x130], rsi
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0xE0]
       mov      rax, 0x7FFA95945F50

G_M000_IG64:                ;; offset=0x06F0
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0xE0]
       sub      rax, r13
       jo       G_M000_IG94
       add      rax, rdi
       jo       G_M000_IG94
       mov      rsi, bword ptr [rbp-0x130]
       mov      qword ptr [rsi], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG90
       mov      rbx, gword ptr [rbp+0x10]

G_M000_IG65:                ;; offset=0x0729
       mov      gword ptr [rbp+0x10], rbx
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG68

G_M000_IG66:                ;; offset=0x0736
       lea      rcx, [rbp-0xE8]
       mov      rax, 0x7FFA95945F50

G_M000_IG67:                ;; offset=0x0747
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r13, qword ptr [rbp-0xE8]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       SHORT G_M000_IG69
       jmp      G_M000_IG91

G_M000_IG68:                ;; offset=0x0761
       xor      r13d, r13d

G_M000_IG69:                ;; offset=0x0764
       mov      rbx, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      r8d, dword ptr [rcx+0x10]
       xor      edx, edx
       mov      dword ptr [rcx+0x10], edx
       test     r8d, r8d
       jle      SHORT G_M000_IG71

G_M000_IG70:                ;; offset=0x077D
       mov      rcx, gword ptr [rcx+0x08]
       xor      edx, edx
       call     [System.Array:Clear(System.Array,int,int)]

G_M000_IG71:                ;; offset=0x0789
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG79

G_M000_IG72:                ;; offset=0x0796
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      SHORT G_M000_IG75

G_M000_IG73:                ;; offset=0x07A2
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r12
       call     CORINFO_HELP_ASSIGN_REF

G_M000_IG74:                ;; offset=0x07B9
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG88

G_M000_IG75:                ;; offset=0x07C2
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG79

G_M000_IG76:                ;; offset=0x07C8
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG93
       mov      eax, r14d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r14d
       cmp      dword ptr [r12+0x50], 1
       jle      SHORT G_M000_IG74

G_M000_IG77:                ;; offset=0x07E9
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG74
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       cmp      dword ptr [rdx+0x08], eax
       ja       SHORT G_M000_IG73

G_M000_IG78:                ;; offset=0x0809
       mov      rdx, r12
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      SHORT G_M000_IG74

G_M000_IG79:                ;; offset=0x0814
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG82

G_M000_IG80:                ;; offset=0x081D
       mov      gword ptr [rbp+0x10], rbx
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 2
       jbe      G_M000_IG93
       add      rsi, 32
       mov      bword ptr [rbp-0x138], rsi
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0xF0]
       mov      rax, 0x7FFA95945F50

G_M000_IG81:                ;; offset=0x0851
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0xF0]
       sub      rax, r13
       jo       G_M000_IG94
       add      rax, rdi
       jo       G_M000_IG94
       mov      rsi, bword ptr [rbp-0x138]
       mov      qword ptr [rsi], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG92
       mov      rbx, gword ptr [rbp+0x10]

G_M000_IG82:                ;; offset=0x088A
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       je       SHORT G_M000_IG86

G_M000_IG83:                ;; offset=0x0894
       cmp      r15d, 2
       je       SHORT G_M000_IG86
       mov      rsi, gword ptr [rbx+0x20]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d

G_M000_IG84:                ;; offset=0x08A4
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG35

G_M000_IG85:                ;; offset=0x08AE
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG93
       mov      edx, r14d
       mov      r12, gword ptr [rcx+8*rdx+0x10]
       inc      r14d
       mov      rcx, rbx
       mov      rdx, r12
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      edi, dword ptr [rsi+0x14]
       je       SHORT G_M000_IG84
       jmp      SHORT G_M000_IG88

G_M000_IG86:                ;; offset=0x08DA
       mov      rax, qword ptr [rbx+0x1C0]
       add      rax, qword ptr [rbp-0x58]
       jo       SHORT G_M000_IG94
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG87:                ;; offset=0x08EE
       vzeroupper
       add      rsp, 296
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG88:                ;; offset=0x0905
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG89:                ;; offset=0x090C
       call     CORINFO_HELP_POLL_GC
       mov      r13, rbx
       jmp      G_M000_IG40

G_M000_IG90:                ;; offset=0x0919
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x10]
       jmp      G_M000_IG65

G_M000_IG91:                ;; offset=0x0927
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG69

G_M000_IG92:                ;; offset=0x0931
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x10]
       jmp      G_M000_IG82

G_M000_IG93:                ;; offset=0x093F
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG94:                ;; offset=0x0945
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG95:                ;; offset=0x094B
       sub      rsp, 40

G_M000_IG96:                ;; offset=0x094F
       cmp      gword ptr [rbp-0x128], 0
       je       SHORT G_M000_IG97
       mov      rcx, gword ptr [rbp-0x128]
       mov      r11, 0x7FF9E88001A8
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG97:                ;; offset=0x096D
       nop

G_M000_IG98:                ;; offset=0x096E
       vzeroupper
       add      rsp, 40
       ret

; Total bytes of code 2422

; Assembly listing for method SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; partially interruptible
; No PGO data
; 3 inlinees with PGO data; 24 single block inlinees; 1 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     r14
       push     rdi
       push     rsi
       push     rbp
       push     rbx
       sub      rsp, 128
       vmovaps  xmmword ptr [rsp+0x70], xmm6
       vmovaps  xmmword ptr [rsp+0x60], xmm7
       vmovaps  xmmword ptr [rsp+0x50], xmm8
       vmovaps  xmmword ptr [rsp+0x40], xmm9
       mov      rbx, rcx
       mov      rsi, r8

G_M000_IG02:                ;; offset=0x002B
       mov      rdi, gword ptr [rdx]
       mov      rbp, gword ptr [rdx+0x08]
       vmovsd   xmm6, qword ptr [rdx+0x10]
       movzx    r14, byte  ptr [rdx+0x20]
       vmovsd   xmm0, qword ptr [rdi+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG04
       jne      SHORT G_M000_IG04

G_M000_IG03:                ;; offset=0x004D
       vmovsd   xmm0, qword ptr [rbp+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG04
       je       G_M000_IG18

G_M000_IG04:                ;; offset=0x0062
       vmovsd   xmm7, qword ptr [rdi+0x30]
       vmovsd   xmm8, qword ptr [rbp+0x30]
       vsubsd   xmm0, xmm7, xmm8
       vdivsd   xmm9, xmm0, qword ptr [rdx+0x18]
       test     r14d, r14d
       je       G_M000_IG07
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG05
       jne      SHORT G_M000_IG05
       vmovsd   xmm7, qword ptr [rbx+0x1D8]
       jmp      SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x0094
       mov      edx, dword ptr [rdi+0x5C]
       mov      ecx, dword ptr [rdi+0x60]
       mov      r8d, dword ptr [rdi+0x64]
       mov      r9d, dword ptr [rdi+0x50]
       mov      eax, r9d
       mov      r10d, 1
       cmp      byte  ptr [rdi+0x54], 0
       cmovne   r9d, r10d
       mov      dword ptr [rsp+0x30], edx
       mov      dword ptr [rsp+0x34], ecx
       mov      dword ptr [rsp+0x38], r8d
       lea      rdx, [rsp+0x30]
       mov      rcx, rbx
       mov      r8d, eax
       call     [SpatialLab.Smoke.SmokeField:LocalRise(SpatialLab.Smoke.Site,int,int):double:this]
       vmovaps  xmm7, xmm0

G_M000_IG06:                ;; offset=0x00D5
       vmulsd   xmm0, xmm7, qword ptr [rdi+0x30]
       vmovsd   xmm1, qword ptr [rbp+0x30]
       vdivsd   xmm1, xmm1, qword ptr [reloc @RWD00]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD08]
       vdivsd   xmm0, xmm0, xmm1
       vmulsd   xmm1, xmm9, qword ptr [reloc @RWD16]
       vaddsd   xmm0, xmm0, xmm1
       jmp      SHORT G_M000_IG11

G_M000_IG07:                ;; offset=0x0101
       vmovsd   xmm0, qword ptr [rbx+0x1E0]
       cmp      byte  ptr [rdi+0x56], 0
       jne      SHORT G_M000_IG08
       cmp      byte  ptr [rbp+0x56], 0
       je       SHORT G_M000_IG09

G_M000_IG08:                ;; offset=0x0114
       vmovsd   xmm1, qword ptr [reloc @RWD24]
       jmp      SHORT G_M000_IG10

G_M000_IG09:                ;; offset=0x011E
       vaddsd   xmm1, xmm8, xmm7
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD32]
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD40]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD48]

G_M000_IG10:                ;; offset=0x0146
       vmulsd   xmm0, xmm0, xmm1
       vmulsd   xmm0, xmm9, xmm0

G_M000_IG11:                ;; offset=0x014E
       vmulsd   xmm7, xmm6, xmm0
       test     r14d, r14d
       je       SHORT G_M000_IG13
       cmp      byte  ptr [rbx+0x295], 0
       je       SHORT G_M000_IG13
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm9, xmm0
       jp       SHORT G_M000_IG12
       je       SHORT G_M000_IG13

G_M000_IG12:                ;; offset=0x016C
       mov      edx, dword ptr [rdi+0x5C]
       mov      ecx, dword ptr [rbp+0x5C]
       cmp      edx, ecx
       cmovl    edx, ecx
       mov      ecx, dword ptr [rbp+0x60]
       mov      r8d, dword ptr [rdi+0x64]
       mov      eax, dword ptr [rbp+0x64]
       cmp      r8d, eax
       cmovl    r8d, eax
       mov      eax, dword ptr [rdi+0x50]
       mov      r10d, dword ptr [rbp+0x50]
       cmp      eax, r10d
       cmovg    eax, r10d
       mov      dword ptr [rsp+0x30], edx
       mov      dword ptr [rsp+0x34], ecx
       mov      dword ptr [rsp+0x38], r8d
       lea      rdx, [rsp+0x30]
       mov      rcx, rbx
       mov      r8d, eax
       call     [SpatialLab.Smoke.SmokeField:Mixing(SpatialLab.Smoke.Site,int):double:this]
       vmulsd   xmm0, xmm0, xmm6
       vmulsd   xmm0, xmm9, xmm0
       vaddsd   xmm7, xmm0, xmm7

G_M000_IG13:                ;; offset=0x01C0
       cmp      gword ptr [rbx+0x80], 0
       jne      SHORT G_M000_IG14
       movzx    rcx, byte  ptr [rbx+0x2F0]
       test     ecx, ecx
       je       SHORT G_M000_IG15

G_M000_IG14:                ;; offset=0x01D5
       vmovsd   qword ptr [rsp+0x20], xmm6
       vmovsd   qword ptr [rsp+0x28], xmm7
       mov      rcx, rbx
       mov      rdx, rdi
       mov      r8, rbp
       mov      r9d, r14d
       call     [SpatialLab.Smoke.SmokeField:AdaptiveRate(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool,double,double):double:this]
       vmovaps  xmm7, xmm0

G_M000_IG15:                ;; offset=0x01F7
       cmp      dword ptr [rbx+0x27C], 2
       jne      SHORT G_M000_IG16
       vmovsd   xmm0, qword ptr [rdi+0x30]
       vsubsd   xmm0, xmm0, qword ptr [rbp+0x30]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD56]
       vucomisd xmm0, qword ptr [reloc @RWD72]
       jbe      SHORT G_M000_IG16
       movzx    rbx, byte  ptr [rdi+0x58]
       mov      rcx, rdi
       mov      rdx, rbp
       mov      r8d, r14d
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       or       eax, ebx
       mov      byte  ptr [rdi+0x58], al
       movzx    rbx, byte  ptr [rbp+0x58]
       mov      rcx, rbp
       mov      rdx, rdi
       mov      r8d, r14d
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       or       eax, ebx
       mov      byte  ptr [rbp+0x58], al

G_M000_IG16:                ;; offset=0x024C
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG17
       je       G_M000_IG18

G_M000_IG17:                ;; offset=0x025C
       mov      rax, qword ptr [rsi]
       add      rax, 1
       jo       G_M000_IG19
       mov      qword ptr [rsi], rax
       vmovsd   xmm0, qword ptr [rdi+0x38]
       vsubsd   xmm0, xmm0, xmm7
       vmovsd   qword ptr [rdi+0x38], xmm0
       vaddsd   xmm0, xmm7, qword ptr [rbp+0x38]
       vmovsd   qword ptr [rbp+0x38], xmm0
       mov      byte  ptr [rbp+0x57], 1
       mov      byte  ptr [rdi+0x57], 1
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       cmovbe   rbp, rdi
       vandps   xmm7, xmm7, xmmword ptr [reloc @RWD80]
       vaddsd   xmm0, xmm7, qword ptr [rbp+0x40]
       vmovsd   qword ptr [rbp+0x40], xmm0
       vmovsd   xmm0, qword ptr [rbp+0x48]
       vmovsd   xmm1, qword ptr [rbp+0x10]
       vmulsd   xmm2, xmm6, qword ptr [reloc @RWD96]
       vdivsd   xmm1, xmm1, xmm2
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, xmm7
       vrangesd xmm2, xmm0, xmm1, 5
       vmovddup xmm3, qword ptr [reloc @RWD104]
       vfixupimmsd xmm0, xmm1, xmm3, 0
       vfixupimmsd xmm2, xmm0, xmm3, 0
       vmovsd   qword ptr [rbp+0x48], xmm2

G_M000_IG18:                ;; offset=0x02F2
       vmovaps  xmm6, xmmword ptr [rsp+0x70]
       vmovaps  xmm7, xmmword ptr [rsp+0x60]
       vmovaps  xmm8, xmmword ptr [rsp+0x50]
       vmovaps  xmm9, xmmword ptr [rsp+0x40]
       add      rsp, 128
       pop      rbx
       pop      rbp
       pop      rsi
       pop      rdi
       pop      r14
       ret

G_M000_IG19:                ;; offset=0x0318
       call     CORINFO_HELP_OVERFLOW
       int3

RWD00  	dq	3FF8000000000000h	;          1.5
RWD08  	dq	3FF0000000000000h	;            1
RWD16  	dq	3FB70A3D70A3D70Ah	;         0.09
RWD24  	dq	3FCC28F5C28F5C29h	;         0.22
RWD32  	dq	3FD0000000000000h	;         0.25
RWD40  	dq	3FC3333333333333h	;         0.15
RWD48  	dq	3FA1EB851EB851ECh	;        0.035
RWD56  	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD72  	dq	3FAEB851EB851EB8h	;         0.06
RWD80  	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD96  	dq	4030000000000000h	;           16
RWD104 	dq	0000000000000001h

; Total bytes of code 798
