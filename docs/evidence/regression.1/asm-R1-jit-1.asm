; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rbp based frame
; fully interruptible
; No PGO data
; 10 inlinees with PGO data; 95 single block inlinees; 9 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       push     r15
       push     r14
       push     r13
       push     r12
       push     rdi
       push     rsi
       push     rbx
       sub      rsp, 344
       vzeroupper
       vmovaps  xmmword ptr [rsp+0x140], xmm6
       vmovaps  xmmword ptr [rsp+0x130], xmm7
       vmovaps  xmmword ptr [rsp+0x120], xmm8
       vmovaps  xmmword ptr [rsp+0x110], xmm9
       lea      rbp, [rsp+0x190]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu32 zmmword ptr [rbp-0x100], zmm4
       vmovdqu32 ymmword ptr [rbp-0xC0], ymm4
       xor      eax, eax
       mov      qword ptr [rbp-0xA0], rax
       mov      rbx, rcx

G_M000_IG02:                ;; offset=0x005C
       mov      rsi, gword ptr [rbx+0x10]
       mov      ecx, dword ptr [rsi+0x14]
       xor      edi, edi
       align    [0 bytes for IG03]

G_M000_IG03:                ;; offset=0x0065
       cmp      edi, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG05

G_M000_IG04:                ;; offset=0x006A
       mov      rcx, gword ptr [rsi+0x08]
       cmp      edi, dword ptr [rcx+0x08]
       jae      G_M000_IG119
       mov      eax, edi
       mov      r14, gword ptr [rcx+8*rax+0x10]
       inc      edi
       mov      byte  ptr [r14+0x59], 0
       jmp      SHORT G_M000_IG03

G_M000_IG05:                ;; offset=0x0087
       xor      esi, esi
       jmp      G_M000_IG25

G_M000_IG06:                ;; offset=0x008E
       mov      rdi, gword ptr [rbx+0x88]
       mov      rax, gword ptr [rdi+0x28]
       test     rax, rax
       jne      SHORT G_M000_IG08

G_M000_IG07:                ;; offset=0x009E
       mov      rcx, 0x7FF9E8D23F90
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       lea      rcx, bword ptr [r14+0x08]
       mov      rdx, rdi
       call     CORINFO_HELP_ASSIGN_REF
       lea      rcx, bword ptr [rdi+0x28]
       mov      rdx, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, r14

G_M000_IG08:                ;; offset=0x00CB
       mov      rcx, gword ptr [rax+0x08]
       lea      rdx, [rbp-0xE0]
       mov      dword ptr [rbp-0x84], esi
       mov      r8d, esi
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.SortedList`2[int,System.ValueTuple`2[SpatialLab.Smoke.Site,double]]:GetValueAtIndex(int):System.ValueTuple`2[SpatialLab.Smoke.Site,double]:this]
       mov      edi, dword ptr [rbp-0xD8]
       mov      dword ptr [rbp-0x104], edi
       mov      r14d, dword ptr [rbp-0xD4]
       mov      r15d, dword ptr [rbp-0xD0]
       vmovsd   xmm0, qword ptr [rbp-0xE0]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG09
       je       G_M000_IG24

G_M000_IG09:                ;; offset=0x0118
       mov      r13d, edi
       mov      r12d, r14d
       mov      eax, r15d
       mov      dword ptr [rbp-0x108], eax
       mov      edx, r13d
       and      edx, -16
       mov      ecx, r12d
       and      ecx, -16
       mov      r8d, eax
       and      r8d, -16
       mov      dword ptr [rbp-0x128], edx
       mov      dword ptr [rbp-0x124], ecx
       mov      dword ptr [rbp-0x120], r8d
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      dword ptr [rbp-0x128], r13d
       mov      dword ptr [rbp-0x124], r12d
       mov      r13d, dword ptr [rbp-0x108]
       mov      dword ptr [rbp-0x120], r13d
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       test     rax, rax
       je       SHORT G_M000_IG13
       cmp      byte  ptr [rax+0x55], 0
       jne      SHORT G_M000_IG13

G_M000_IG10:                ;; offset=0x0194
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG12

G_M000_IG11:                ;; offset=0x019A
       mov      rcx, rbx
       mov      rdx, rax
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      dword ptr [rbp-0x128], edi
       mov      dword ptr [rbp-0x124], r14d
       mov      dword ptr [rbp-0x120], r15d
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       cmp      dword ptr [rax+0x50], 1
       jg       SHORT G_M000_IG11

G_M000_IG12:                ;; offset=0x01D0
       mov      byte  ptr [rax+0x59], 1

G_M000_IG13:                ;; offset=0x01D4
       cmp      dword ptr [rbx+0x27C], 3
       jne      G_M000_IG24
       mov      r13d, -4

G_M000_IG14:                ;; offset=0x01E7
       mov      r12d, -4
       mov      eax, edi
       add      eax, r13d
       jo       G_M000_IG120
       mov      dword ptr [rbp-0x12C], eax

G_M000_IG15:                ;; offset=0x01FE
       mov      r8d, -4
       mov      r10d, r14d
       add      r10d, r12d
       jo       G_M000_IG120
       mov      dword ptr [rbp-0x130], r10d

G_M000_IG16:                ;; offset=0x0217
       mov      r9d, eax
       mov      r11d, r10d
       mov      dword ptr [rbp-0x88], r8d
       mov      ecx, r15d
       add      ecx, r8d
       jo       G_M000_IG120
       mov      dword ptr [rbp-0x10C], r9d
       mov      dword ptr [rbp-0x110], r11d
       mov      dword ptr [rbp-0x114], ecx
       mov      edx, r9d
       and      edx, -16
       mov      esi, r11d
       and      esi, -16
       mov      edi, ecx
       and      edi, -16
       mov      dword ptr [rbp-0x128], edx
       mov      dword ptr [rbp-0x124], esi
       mov      dword ptr [rbp-0x120], edi
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      esi, dword ptr [rbp-0x10C]
       mov      dword ptr [rbp-0x128], esi
       mov      edi, dword ptr [rbp-0x110]
       mov      dword ptr [rbp-0x124], edi
       mov      eax, dword ptr [rbp-0x114]
       mov      dword ptr [rbp-0x120], eax
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       test     rax, rax
       je       SHORT G_M000_IG21

G_M000_IG17:                ;; offset=0x02B0
       cmp      byte  ptr [rax+0x55], 0
       jne      SHORT G_M000_IG21

G_M000_IG18:                ;; offset=0x02B6
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG20

G_M000_IG19:                ;; offset=0x02BC
       mov      rcx, rbx
       mov      rdx, rax
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      dword ptr [rbp-0x128], esi
       mov      dword ptr [rbp-0x124], edi
       mov      eax, dword ptr [rbp-0x114]
       mov      dword ptr [rbp-0x120], eax
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       cmp      dword ptr [rax+0x50], 1
       jg       SHORT G_M000_IG19

G_M000_IG20:                ;; offset=0x02F6
       mov      byte  ptr [rax+0x59], 1

G_M000_IG21:                ;; offset=0x02FA
       mov      esi, dword ptr [rbp-0x88]
       add      esi, 4
       cmp      esi, 4
       mov      r8d, esi
       mov      eax, dword ptr [rbp-0x12C]
       mov      r10d, dword ptr [rbp-0x130]
       jle      G_M000_IG16

G_M000_IG22:                ;; offset=0x031C
       add      r12d, 4
       cmp      r12d, 4
       jle      G_M000_IG15

G_M000_IG23:                ;; offset=0x032A
       add      r13d, 4
       cmp      r13d, 4
       mov      edi, dword ptr [rbp-0x104]
       jle      G_M000_IG14

G_M000_IG24:                ;; offset=0x033E
       mov      esi, dword ptr [rbp-0x84]
       add      esi, 1
       jo       G_M000_IG120

G_M000_IG25:                ;; offset=0x034D
       mov      rcx, gword ptr [rbx+0x88]
       cmp      esi, dword ptr [rcx+0x30]
       jl       G_M000_IG06

G_M000_IG26:                ;; offset=0x035D
       cmp      dword ptr [rbx+0x274], 16
       jle      G_M000_IG34

G_M000_IG27:                ;; offset=0x036A
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      ecx, ecx
       xor      r14d, r14d
       jmp      G_M000_IG31
       align    [2 bytes for IG41]

G_M000_IG28:                ;; offset=0x0386
       xor      r13d, r13d

G_M000_IG29:                ;; offset=0x0389
       lea      rcx, bword ptr [r15+0x5C]
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp-0x98]
       mov      r8d, r13d
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       mov      edx, dword ptr [rbp-0x98]
       and      edx, -16
       mov      ecx, dword ptr [rbp-0x94]
       and      ecx, -16
       mov      eax, dword ptr [rbp-0x90]
       and      eax, -16
       mov      dword ptr [rbp-0x128], edx
       mov      dword ptr [rbp-0x124], ecx
       mov      dword ptr [rbp-0x120], eax
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       lea      rdx, [rbp-0x98]
       mov      r8d, r13d
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       mov      edx, dword ptr [rbp-0x98]
       and      edx, -16
       mov      ecx, dword ptr [rbp-0x94]
       and      ecx, -16
       mov      eax, dword ptr [rbp-0x90]
       and      eax, -16
       mov      dword ptr [rbp-0x128], edx
       mov      dword ptr [rbp-0x124], ecx
       mov      dword ptr [rbp-0x120], eax
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       inc      r13d
       cmp      r13d, 3
       jl       G_M000_IG29

G_M000_IG30:                ;; offset=0x0442
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG114

G_M000_IG31:                ;; offset=0x044B
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG34

G_M000_IG32:                ;; offset=0x0451
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG119
       mov      r9d, r14d
       mov      rcx, gword ptr [rcx+8*r9+0x10]
       mov      r15, rcx
       inc      r14d
       vmovsd   xmm0, qword ptr [r15+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       G_M000_IG28
       jne      G_M000_IG28

G_M000_IG33:                ;; offset=0x0487
       cmp      byte  ptr [r15+0x59], 0
       je       SHORT G_M000_IG30
       jmp      G_M000_IG28

G_M000_IG34:                ;; offset=0x0493
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:PinOpenings():this]
       xor      r15d, r15d
       jmp      SHORT G_M000_IG36

G_M000_IG35:                ;; offset=0x04A1
       add      r15d, 1
       jo       G_M000_IG120

G_M000_IG36:                ;; offset=0x04AB
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      gword ptr [rbp+0x10], rbx
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG39

G_M000_IG37:                ;; offset=0x04C1
       lea      rcx, [rbp-0xE8]
       mov      rax, 0x7FFA95945F50

G_M000_IG38:                ;; offset=0x04D2
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rbx, qword ptr [rbp-0xE8]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG115
       mov      r13, rbx
       jmp      SHORT G_M000_IG40

G_M000_IG39:                ;; offset=0x04ED
       xor      edx, edx
       xor      r13d, r13d

G_M000_IG40:                ;; offset=0x04F2
       mov      rbx, gword ptr [rbp+0x10]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edx, dword ptr [rsi+0x14]
       xor      r14d, r14d

G_M000_IG41:                ;; offset=0x0500
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG45

G_M000_IG42:                ;; offset=0x0506
       mov      rdx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rdx+0x08]
       jae      G_M000_IG119
       mov      ecx, r14d
       mov      rdx, gword ptr [rdx+8*rcx+0x10]
       mov      r12, rdx
       inc      r14d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      edx, edx
       mov      qword ptr [r12+0x48], rdx

G_M000_IG43:                ;; offset=0x053E
       mov      qword ptr [r12+0x40], rdx

G_M000_IG44:                ;; offset=0x0543
       mov      qword ptr [r12+0x38], rdx
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0
       jmp      SHORT G_M000_IG41

G_M000_IG45:                ;; offset=0x0558
       xor      edx, edx
       mov      qword ptr [rbx+0x130], rdx

G_M000_IG46:                ;; offset=0x0561
       mov      qword ptr [rbx+0x128], rdx

G_M000_IG47:                ;; offset=0x0568
       mov      qword ptr [rbx+0x120], rdx

G_M000_IG48:                ;; offset=0x056F
       mov      qword ptr [rbx+0x118], rdx

G_M000_IG49:                ;; offset=0x0576
       mov      qword ptr [rbx+0x110], rdx

G_M000_IG50:                ;; offset=0x057D
       mov      qword ptr [rbx+0x108], rdx

G_M000_IG51:                ;; offset=0x0584
       mov      qword ptr [rbx+0x100], rdx

G_M000_IG52:                ;; offset=0x058B
       mov      qword ptr [rbx+0xF8], rdx
       mov      rdx, qword ptr [rbx+0x1C8]
       mov      rcx, gword ptr [rbx+0x28]
       mov      ecx, dword ptr [rcx+0x10]
       add      ecx, dword ptr [rbx+0x254]
       jo       G_M000_IG120
       movsxd   rcx, ecx
       add      rdx, rcx
       jo       G_M000_IG120
       mov      qword ptr [rbx+0x1C8], rdx
       xor      edx, edx
       mov      qword ptr [rbp-0xA0], rdx
       cmp      dword ptr [rbx+0x250], 1
       je       G_M000_IG85

G_M000_IG53:                ;; offset=0x05D5
       mov      rsi, gword ptr [rbx+0x28]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      G_M000_IG82

G_M000_IG54:                ;; offset=0x05E4
       mov      edx, dword ptr [r12+0x5C]
       mov      ecx, dword ptr [r12+0x60]
       mov      r8d, dword ptr [r12+0x64]
       mov      r9d, dword ptr [r12+0x50]
       mov      r11d, r9d
       cmp      byte  ptr [r12+0x54], 0
       je       SHORT G_M000_IG55
       mov      r9d, 1

G_M000_IG55:                ;; offset=0x0609
       mov      dword ptr [rbp-0x128], edx
       mov      dword ptr [rbp-0x124], ecx
       mov      dword ptr [rbp-0x120], r8d
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       mov      r8d, r11d
       call     [SpatialLab.Smoke.SmokeField:LocalRise(SpatialLab.Smoke.Site,int,int):double:this]
       vmovaps  xmm7, xmm0

G_M000_IG56:                ;; offset=0x0633
       vmulsd   xmm0, xmm7, qword ptr [r12+0x30]
       mov      rax, gword ptr [rbp-0x150]
       vmovsd   xmm1, qword ptr [rax+0x30]
       vdivsd   xmm1, xmm1, qword ptr [reloc @RWD00]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD08]
       vdivsd   xmm0, xmm0, xmm1
       vmulsd   xmm1, xmm9, qword ptr [reloc @RWD16]
       vaddsd   xmm0, xmm0, xmm1
       jmp      SHORT G_M000_IG61

G_M000_IG57:                ;; offset=0x0668
       vmovsd   xmm0, qword ptr [rbx+0x1E0]
       cmp      byte  ptr [r12+0x56], 0
       jne      SHORT G_M000_IG58
       mov      rax, gword ptr [rbp-0x150]
       cmp      byte  ptr [rax+0x56], 0
       je       SHORT G_M000_IG59

G_M000_IG58:                ;; offset=0x0684
       vmovsd   xmm1, qword ptr [reloc @RWD24]
       jmp      SHORT G_M000_IG60

G_M000_IG59:                ;; offset=0x068E
       vaddsd   xmm1, xmm8, xmm7
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD32]
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD40]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD48]

G_M000_IG60:                ;; offset=0x06B6
       vmulsd   xmm0, xmm0, xmm1
       vmulsd   xmm0, xmm9, xmm0

G_M000_IG61:                ;; offset=0x06BE
       vmulsd   xmm7, xmm6, xmm0
       mov      r10d, dword ptr [rbp-0x118]
       test     r10d, r10d
       mov      r10d, dword ptr [rbp-0x118]
       jne      SHORT G_M000_IG63

G_M000_IG62:                ;; offset=0x06D5
       mov      rax, gword ptr [rbp-0x150]
       jmp      G_M000_IG72

G_M000_IG63:                ;; offset=0x06E1
       cmp      byte  ptr [rbx+0x295], 0
       jne      SHORT G_M000_IG65

G_M000_IG64:                ;; offset=0x06EA
       mov      rax, gword ptr [rbp-0x150]
       jmp      G_M000_IG72

G_M000_IG65:                ;; offset=0x06F6
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm9, xmm0
       jp       SHORT G_M000_IG67
       jne      SHORT G_M000_IG67

G_M000_IG66:                ;; offset=0x0702
       mov      rax, gword ptr [rbp-0x150]
       jmp      G_M000_IG72

G_M000_IG67:                ;; offset=0x070E
       mov      edx, dword ptr [r12+0x5C]
       mov      rax, gword ptr [rbp-0x150]
       mov      ecx, dword ptr [rax+0x5C]
       cmp      edx, ecx
       jl       G_M000_IG77

G_M000_IG68:                ;; offset=0x0725
       mov      ecx, dword ptr [rax+0x60]
       mov      r8d, dword ptr [r12+0x64]
       mov      r9d, dword ptr [rax+0x64]
       cmp      r8d, r9d
       jl       G_M000_IG78

G_M000_IG69:                ;; offset=0x073A
       mov      r9d, dword ptr [r12+0x50]
       mov      r11d, dword ptr [rax+0x50]
       cmp      r9d, r11d
       jg       G_M000_IG79

G_M000_IG70:                ;; offset=0x074C
       mov      rax, gword ptr [rbp-0x150]

G_M000_IG71:                ;; offset=0x0753
       mov      dword ptr [rbp-0x128], edx
       mov      dword ptr [rbp-0x124], ecx
       mov      dword ptr [rbp-0x120], r8d
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       mov      r8d, r9d
       call     [SpatialLab.Smoke.SmokeField:Mixing(SpatialLab.Smoke.Site,int):double:this]
       vmulsd   xmm0, xmm0, xmm6
       vmulsd   xmm0, xmm9, xmm0
       vaddsd   xmm7, xmm0, xmm7
       mov      rax, gword ptr [rbp-0x150]
       mov      r10d, dword ptr [rbp-0x118]

G_M000_IG72:                ;; offset=0x0793
       cmp      gword ptr [rbx+0x80], 0
       jne      SHORT G_M000_IG73
       movzx    rcx, byte  ptr [rbx+0x2F0]
       test     ecx, ecx
       je       SHORT G_M000_IG74

G_M000_IG73:                ;; offset=0x07A8
       vmovsd   qword ptr [rsp+0x20], xmm6
       vmovsd   qword ptr [rsp+0x28], xmm7
       mov      rcx, rbx
       mov      rdx, r12
       mov      r8, rax
       mov      r9d, r10d
       call     [SpatialLab.Smoke.SmokeField:AdaptiveRate(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool,double,double):double:this]
       vmovaps  xmm7, xmm0
       mov      rax, gword ptr [rbp-0x150]
       mov      r10d, dword ptr [rbp-0x118]

G_M000_IG74:                ;; offset=0x07D8
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG75
       vmovsd   xmm0, qword ptr [r12+0x30]
       vsubsd   xmm0, xmm0, qword ptr [rax+0x30]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD56]
       vucomisd xmm0, qword ptr [reloc @RWD72]
       jbe      SHORT G_M000_IG75
       movzx    r9, byte  ptr [r12+0x58]
       mov      dword ptr [rbp-0x154], r9d
       mov      rcx, r12
       mov      rdx, rax
       mov      r8d, r10d
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       movzx    rcx, dword ptr [rbp-0x154]
       or       ecx, eax
       mov      byte  ptr [r12+0x58], cl
       mov      rax, gword ptr [rbp-0x150]
       movzx    r10, byte  ptr [rax+0x58]
       mov      dword ptr [rbp-0x154], r10d
       mov      rcx, rax
       mov      rdx, r12
       mov      r8d, dword ptr [rbp-0x118]
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       movzx    rcx, dword ptr [rbp-0x154]
       or       ecx, eax
       mov      rax, gword ptr [rbp-0x150]
       mov      byte  ptr [rax+0x58], cl

G_M000_IG75:                ;; offset=0x0866
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG76
       je       G_M000_IG81

G_M000_IG76:                ;; offset=0x0876
       mov      rcx, qword ptr [rbp-0xA0]
       add      rcx, 1
       jo       G_M000_IG120
       mov      qword ptr [rbp-0xA0], rcx
       vmovsd   xmm0, qword ptr [r12+0x38]
       vsubsd   xmm0, xmm0, xmm7
       vmovsd   qword ptr [r12+0x38], xmm0
       vaddsd   xmm0, xmm7, qword ptr [rax+0x38]
       vmovsd   qword ptr [rax+0x38], xmm0
       mov      byte  ptr [rax+0x57], 1
       mov      byte  ptr [r12+0x57], 1
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       ja       SHORT G_M000_IG80
       mov      rax, r12
       jmp      SHORT G_M000_IG80

G_M000_IG77:                ;; offset=0x08C3
       mov      edx, ecx
       jmp      G_M000_IG68

G_M000_IG78:                ;; offset=0x08CA
       mov      r8d, r9d
       jmp      G_M000_IG69

G_M000_IG79:                ;; offset=0x08D2
       mov      rax, gword ptr [rbp-0x150]
       mov      r9d, r11d
       jmp      G_M000_IG71

G_M000_IG80:                ;; offset=0x08E1
       vandps   xmm7, xmm7, xmmword ptr [reloc @RWD80]
       vaddsd   xmm0, xmm7, qword ptr [rax+0x40]
       vmovsd   qword ptr [rax+0x40], xmm0
       vmovsd   xmm0, qword ptr [rax+0x48]
       vmovsd   xmm1, qword ptr [rax+0x10]
       vmulsd   xmm2, xmm6, qword ptr [reloc @RWD96]
       vdivsd   xmm1, xmm1, xmm2
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, xmm7
       vrangesd xmm2, xmm0, xmm1, 5
       vmovddup xmm3, qword ptr [reloc @RWD104]
       vfixupimmsd xmm0, xmm1, xmm3, 0
       vfixupimmsd xmm2, xmm0, xmm3, 0
       vmovsd   qword ptr [rax+0x48], xmm2

G_M000_IG81:                ;; offset=0x093B
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG114

G_M000_IG82:                ;; offset=0x0944
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG88
       mov      rdx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rdx+0x08]
       jae      G_M000_IG119
       lea      rcx, [r14+4*r14]
       lea      rdx, bword ptr [rdx+8*rcx+0x10]
       mov      r12, gword ptr [rdx]
       mov      rax, gword ptr [rdx+0x08]
       mov      gword ptr [rbp-0x150], rax
       vmovsd   xmm6, qword ptr [rdx+0x10]
       vmovsd   xmm0, qword ptr [rdx+0x18]
       movzx    r10, byte  ptr [rdx+0x20]
       mov      dword ptr [rbp-0x118], r10d
       inc      r14d
       vmovsd   xmm1, qword ptr [r12+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG84
       jne      SHORT G_M000_IG84

G_M000_IG83:                ;; offset=0x099F
       vmovsd   xmm1, qword ptr [rax+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG84
       je       SHORT G_M000_IG81

G_M000_IG84:                ;; offset=0x09B0
       vmovsd   xmm7, qword ptr [r12+0x30]
       vmovsd   xmm8, qword ptr [rax+0x30]
       vsubsd   xmm1, xmm7, xmm8
       vdivsd   xmm9, xmm1, xmm0
       test     r10d, r10d
       je       G_M000_IG57
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       G_M000_IG54
       jne      G_M000_IG54
       vmovsd   xmm7, qword ptr [rbx+0x1D8]
       jmp      G_M000_IG56

G_M000_IG85:                ;; offset=0x09EE
       mov      rcx, 0x7FF9E8D26658
       call     CORINFO_HELP_NEWSFAST
       mov      rsi, rax
       mov      dword ptr [rsi+0x18], -2
       mov      rcx, qword ptr GS:[0x0058]
       mov      rcx, qword ptr [rcx+0x40]
       add      rcx, 608
       mov      ecx, dword ptr [rcx+0x10]
       mov      dword ptr [rsi+0x1C], ecx
       lea      rcx, bword ptr [rsi+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, rsi
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp-0x138], rax

G_M000_IG86:                ;; offset=0x0A3D
       mov      rcx, gword ptr [rbp-0x138]
       mov      r11, 0x7FF9E87D0198
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       SHORT G_M000_IG87
       lea      rdx, [rbp-0xC8]
       mov      rcx, gword ptr [rbp-0x138]
       mov      r11, 0x7FF9E87D01A0
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       lea      r8, [rbp-0xA0]
       lea      rdx, [rbp-0xC8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG86

G_M000_IG87:                ;; offset=0x0A89
       mov      rcx, gword ptr [rbp-0x138]
       mov      r11, 0x7FF9E87D01A8
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG88:                ;; offset=0x0A9D
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG91

G_M000_IG89:                ;; offset=0x0AA6
       mov      gword ptr [rbp+0x10], rbx
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 3
       jbe      G_M000_IG119
       add      rsi, 40
       mov      bword ptr [rbp-0x140], rsi
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0xF0]
       mov      rax, 0x7FFA95945F50

G_M000_IG90:                ;; offset=0x0ADA
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0xF0]
       sub      rax, r13
       jo       G_M000_IG120
       add      rax, rdi
       jo       G_M000_IG120
       mov      rsi, bword ptr [rbp-0x140]
       mov      qword ptr [rsi], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG116
       mov      rbx, gword ptr [rbp+0x10]

G_M000_IG91:                ;; offset=0x0B10
       mov      gword ptr [rbp+0x10], rbx
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG94

G_M000_IG92:                ;; offset=0x0B1D
       lea      rcx, [rbp-0xF8]
       mov      rax, 0x7FFA95945F50

G_M000_IG93:                ;; offset=0x0B2E
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r13, qword ptr [rbp-0xF8]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       SHORT G_M000_IG95
       jmp      G_M000_IG117

G_M000_IG94:                ;; offset=0x0B45
       xor      r13d, r13d

G_M000_IG95:                ;; offset=0x0B48
       mov      rbx, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      r8d, dword ptr [rcx+0x10]
       xor      edx, edx
       mov      dword ptr [rcx+0x10], edx
       test     r8d, r8d
       jle      SHORT G_M000_IG97

G_M000_IG96:                ;; offset=0x0B61
       mov      rcx, gword ptr [rcx+0x08]
       xor      edx, edx
       call     [System.Array:Clear(System.Array,int,int)]

G_M000_IG97:                ;; offset=0x0B6D
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG105

G_M000_IG98:                ;; offset=0x0B7A
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      SHORT G_M000_IG101

G_M000_IG99:                ;; offset=0x0B86
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r12
       call     CORINFO_HELP_ASSIGN_REF

G_M000_IG100:                ;; offset=0x0B9D
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG114

G_M000_IG101:                ;; offset=0x0BA6
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG105

G_M000_IG102:                ;; offset=0x0BAC
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG119
       mov      eax, r14d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r14d
       cmp      dword ptr [r12+0x50], 1
       jle      SHORT G_M000_IG100

G_M000_IG103:                ;; offset=0x0BCD
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG100
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       cmp      dword ptr [rdx+0x08], eax
       ja       SHORT G_M000_IG99

G_M000_IG104:                ;; offset=0x0BED
       mov      rdx, r12
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      SHORT G_M000_IG100

G_M000_IG105:                ;; offset=0x0BF8
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG108

G_M000_IG106:                ;; offset=0x0C01
       mov      gword ptr [rbp+0x10], rbx
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 2
       jbe      G_M000_IG119
       add      rsi, 32
       mov      bword ptr [rbp-0x148], rsi
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0x100]
       mov      rax, 0x7FFA95945F50

G_M000_IG107:                ;; offset=0x0C35
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0x100]
       sub      rax, r13
       jo       G_M000_IG120
       add      rax, rdi
       jo       G_M000_IG120
       mov      rsi, bword ptr [rbp-0x148]
       mov      qword ptr [rsi], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG118
       mov      rbx, gword ptr [rbp+0x10]

G_M000_IG108:                ;; offset=0x0C6B
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       je       SHORT G_M000_IG112

G_M000_IG109:                ;; offset=0x0C75
       cmp      r15d, 2
       je       SHORT G_M000_IG112
       mov      rsi, gword ptr [rbx+0x20]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d

G_M000_IG110:                ;; offset=0x0C85
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG35

G_M000_IG111:                ;; offset=0x0C8F
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG119
       mov      edx, r14d
       mov      r12, gword ptr [rcx+8*rdx+0x10]
       inc      r14d
       mov      rcx, rbx
       mov      rdx, r12
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      edi, dword ptr [rsi+0x14]
       je       SHORT G_M000_IG110
       jmp      SHORT G_M000_IG114

G_M000_IG112:                ;; offset=0x0CBB
       mov      rax, qword ptr [rbx+0x1C0]
       add      rax, qword ptr [rbp-0xA0]
       jo       SHORT G_M000_IG120
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG113:                ;; offset=0x0CD2
       vmovaps  xmm6, xmmword ptr [rsp+0x140]
       vmovaps  xmm7, xmmword ptr [rsp+0x130]
       vmovaps  xmm8, xmmword ptr [rsp+0x120]
       vmovaps  xmm9, xmmword ptr [rsp+0x110]
       add      rsp, 344
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG114:                ;; offset=0x0D06
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG115:                ;; offset=0x0D0D
       call     CORINFO_HELP_POLL_GC
       mov      r13, rbx
       jmp      G_M000_IG40

G_M000_IG116:                ;; offset=0x0D1A
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x10]
       jmp      G_M000_IG91

G_M000_IG117:                ;; offset=0x0D28
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG95

G_M000_IG118:                ;; offset=0x0D32
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x10]
       jmp      G_M000_IG108

G_M000_IG119:                ;; offset=0x0D40
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG120:                ;; offset=0x0D46
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG121:                ;; offset=0x0D4C
       sub      rsp, 56
       vzeroupper

G_M000_IG122:                ;; offset=0x0D53
       cmp      gword ptr [rbp-0x138], 0
       je       SHORT G_M000_IG123
       mov      rcx, gword ptr [rbp-0x138]
       mov      r11, 0x7FF9E87D01A8
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG123:                ;; offset=0x0D71
       nop

G_M000_IG124:                ;; offset=0x0D72
       add      rsp, 56
       ret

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

; Total bytes of code 3447
