; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rbp based frame
; fully interruptible
; No PGO data
; 13 inlinees with PGO data; 119 single block inlinees; 12 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       push     r15
       push     r14
       push     r13
       push     r12
       push     rdi
       push     rsi
       push     rbx
       sub      rsp, 360
       vzeroupper
       vmovaps  xmmword ptr [rsp+0x150], xmm6
       vmovaps  xmmword ptr [rsp+0x140], xmm7
       vmovaps  xmmword ptr [rsp+0x130], xmm8
       vmovaps  xmmword ptr [rsp+0x120], xmm9
       lea      rbp, [rsp+0x1A0]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu32 zmmword ptr [rbp-0x100], zmm4
       vmovdqu32 ymmword ptr [rbp-0xC0], ymm4
       mov      rbx, rcx

G_M000_IG02:                ;; offset=0x0053
       mov      rsi, gword ptr [rbx+0x10]
       mov      ecx, dword ptr [rsi+0x14]
       xor      edi, edi
       align    [0 bytes for IG03]

G_M000_IG03:                ;; offset=0x005C
       cmp      edi, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG05

G_M000_IG04:                ;; offset=0x0061
       mov      rcx, gword ptr [rsi+0x08]
       cmp      edi, dword ptr [rcx+0x08]
       jae      G_M000_IG143
       mov      eax, edi
       mov      r14, gword ptr [rcx+8*rax+0x10]
       inc      edi
       mov      byte  ptr [r14+0x59], 0
       jmp      SHORT G_M000_IG03

G_M000_IG05:                ;; offset=0x007E
       xor      esi, esi
       jmp      G_M000_IG25

G_M000_IG06:                ;; offset=0x0085
       mov      rdi, gword ptr [rbx+0x88]
       mov      rax, gword ptr [rdi+0x28]
       test     rax, rax
       jne      SHORT G_M000_IG08

G_M000_IG07:                ;; offset=0x0095
       mov      rcx, 0x7FF9E8D13F90
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       lea      rcx, bword ptr [r14+0x08]
       mov      rdx, rdi
       call     CORINFO_HELP_ASSIGN_REF
       lea      rcx, bword ptr [rdi+0x28]
       mov      rdx, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, r14

G_M000_IG08:                ;; offset=0x00C2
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

G_M000_IG09:                ;; offset=0x010F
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

G_M000_IG10:                ;; offset=0x018B
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG12

G_M000_IG11:                ;; offset=0x0191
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

G_M000_IG12:                ;; offset=0x01C7
       mov      byte  ptr [rax+0x59], 1

G_M000_IG13:                ;; offset=0x01CB
       cmp      dword ptr [rbx+0x27C], 3
       jne      G_M000_IG24
       mov      r13d, -4

G_M000_IG14:                ;; offset=0x01DE
       mov      r12d, -4
       mov      eax, edi
       add      eax, r13d
       jo       G_M000_IG144
       mov      dword ptr [rbp-0x12C], eax

G_M000_IG15:                ;; offset=0x01F5
       mov      r8d, -4
       mov      r10d, r14d
       add      r10d, r12d
       jo       G_M000_IG144
       mov      dword ptr [rbp-0x130], r10d

G_M000_IG16:                ;; offset=0x020E
       mov      r9d, eax
       mov      r11d, r10d
       mov      dword ptr [rbp-0x88], r8d
       mov      ecx, r15d
       add      ecx, r8d
       jo       G_M000_IG144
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

G_M000_IG17:                ;; offset=0x02A7
       cmp      byte  ptr [rax+0x55], 0
       jne      SHORT G_M000_IG21

G_M000_IG18:                ;; offset=0x02AD
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG20

G_M000_IG19:                ;; offset=0x02B3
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

G_M000_IG20:                ;; offset=0x02ED
       mov      byte  ptr [rax+0x59], 1

G_M000_IG21:                ;; offset=0x02F1
       mov      esi, dword ptr [rbp-0x88]
       add      esi, 4
       cmp      esi, 4
       mov      r8d, esi
       mov      eax, dword ptr [rbp-0x12C]
       mov      r10d, dword ptr [rbp-0x130]
       jle      G_M000_IG16

G_M000_IG22:                ;; offset=0x0313
       add      r12d, 4
       cmp      r12d, 4
       jle      G_M000_IG15

G_M000_IG23:                ;; offset=0x0321
       add      r13d, 4
       cmp      r13d, 4
       mov      edi, dword ptr [rbp-0x104]
       jle      G_M000_IG14

G_M000_IG24:                ;; offset=0x0335
       mov      esi, dword ptr [rbp-0x84]
       add      esi, 1
       jo       G_M000_IG144

G_M000_IG25:                ;; offset=0x0344
       mov      rcx, gword ptr [rbx+0x88]
       cmp      esi, dword ptr [rcx+0x30]
       jl       G_M000_IG06

G_M000_IG26:                ;; offset=0x0354
       cmp      dword ptr [rbx+0x274], 16
       jle      G_M000_IG34

G_M000_IG27:                ;; offset=0x0361
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      ecx, ecx
       xor      r14d, r14d
       jmp      G_M000_IG31
       align    [0 bytes for IG41]

G_M000_IG28:                ;; offset=0x037B
       xor      r13d, r13d

G_M000_IG29:                ;; offset=0x037E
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

G_M000_IG30:                ;; offset=0x0437
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG138

G_M000_IG31:                ;; offset=0x0440
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG34

G_M000_IG32:                ;; offset=0x0446
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG143
       mov      r9d, r14d
       mov      rcx, gword ptr [rcx+8*r9+0x10]
       mov      r15, rcx
       inc      r14d
       vmovsd   xmm0, qword ptr [r15+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       G_M000_IG28
       jne      G_M000_IG28

G_M000_IG33:                ;; offset=0x047C
       cmp      byte  ptr [r15+0x59], 0
       je       SHORT G_M000_IG30
       jmp      G_M000_IG28

G_M000_IG34:                ;; offset=0x0488
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:PinOpenings():this]
       xor      r15d, r15d
       mov      dword ptr [rbp-0x9C], r15d
       jmp      SHORT G_M000_IG36

G_M000_IG35:                ;; offset=0x049D
       add      r15d, 1
       jo       G_M000_IG144
       mov      dword ptr [rbp-0x9C], r15d

G_M000_IG36:                ;; offset=0x04AE
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      gword ptr [rbp+0x10], rbx
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG39

G_M000_IG37:                ;; offset=0x04C4
       lea      rcx, [rbp-0xE8]
       mov      rax, 0x7FFA95945F50

G_M000_IG38:                ;; offset=0x04D5
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rbx, qword ptr [rbp-0xE8]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG139
       mov      r13, rbx
       jmp      SHORT G_M000_IG40

G_M000_IG39:                ;; offset=0x04F0
       xor      edx, edx
       xor      r13d, r13d

G_M000_IG40:                ;; offset=0x04F5
       mov      rbx, gword ptr [rbp+0x10]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edx, dword ptr [rsi+0x14]
       xor      r14d, r14d

G_M000_IG41:                ;; offset=0x0503
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG45

G_M000_IG42:                ;; offset=0x0509
       mov      rdx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rdx+0x08]
       jae      G_M000_IG143
       mov      ecx, r14d
       mov      rdx, gword ptr [rdx+8*rcx+0x10]
       mov      r12, rdx
       inc      r14d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      edx, edx
       mov      qword ptr [r12+0x48], rdx

G_M000_IG43:                ;; offset=0x0541
       mov      qword ptr [r12+0x40], rdx

G_M000_IG44:                ;; offset=0x0546
       mov      qword ptr [r12+0x38], rdx
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0
       jmp      SHORT G_M000_IG41

G_M000_IG45:                ;; offset=0x055B
       xor      edx, edx
       mov      qword ptr [rbx+0x130], rdx

G_M000_IG46:                ;; offset=0x0564
       mov      qword ptr [rbx+0x128], rdx

G_M000_IG47:                ;; offset=0x056B
       mov      qword ptr [rbx+0x120], rdx

G_M000_IG48:                ;; offset=0x0572
       mov      qword ptr [rbx+0x118], rdx

G_M000_IG49:                ;; offset=0x0579
       mov      qword ptr [rbx+0x110], rdx

G_M000_IG50:                ;; offset=0x0580
       mov      qword ptr [rbx+0x108], rdx

G_M000_IG51:                ;; offset=0x0587
       mov      qword ptr [rbx+0x100], rdx

G_M000_IG52:                ;; offset=0x058E
       mov      qword ptr [rbx+0xF8], rdx
       mov      rdx, qword ptr [rbx+0x1C8]
       mov      rcx, gword ptr [rbx+0x28]
       mov      ecx, dword ptr [rcx+0x10]
       add      ecx, dword ptr [rbx+0x254]
       jo       G_M000_IG144
       movsxd   rcx, ecx
       add      rdx, rcx
       jo       G_M000_IG144
       mov      qword ptr [rbx+0x1C8], rdx
       xor      esi, esi
       cmp      dword ptr [rbx+0x250], 1
       je       G_M000_IG85

G_M000_IG53:                ;; offset=0x05D1
       mov      rdi, gword ptr [rbx+0x28]
       mov      r14d, dword ptr [rdi+0x14]
       xor      r12d, r12d
       jmp      G_M000_IG82

G_M000_IG54:                ;; offset=0x05E1
       mov      edx, dword ptr [rax+0x5C]
       mov      ecx, dword ptr [rax+0x60]
       mov      r8d, dword ptr [rax+0x64]
       mov      r9d, dword ptr [rax+0x50]
       mov      r15d, r9d
       cmp      byte  ptr [rax+0x54], 0
       je       SHORT G_M000_IG55
       mov      r9d, 1

G_M000_IG55:                ;; offset=0x05FE
       mov      dword ptr [rbp-0x128], edx
       mov      dword ptr [rbp-0x124], ecx
       mov      dword ptr [rbp-0x120], r8d
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       mov      r8d, r15d
       call     [SpatialLab.Smoke.SmokeField:LocalRise(SpatialLab.Smoke.Site,int,int):double:this]
       vmovaps  xmm7, xmm0
       mov      rax, gword ptr [rbp-0x158]

G_M000_IG56:                ;; offset=0x062F
       vmulsd   xmm0, xmm7, qword ptr [rax+0x30]
       mov      r10, gword ptr [rbp-0x160]
       vmovsd   xmm1, qword ptr [r10+0x30]
       vdivsd   xmm1, xmm1, qword ptr [reloc @RWD00]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD08]
       vdivsd   xmm0, xmm0, xmm1
       vmulsd   xmm1, xmm9, qword ptr [reloc @RWD16]
       vaddsd   xmm0, xmm0, xmm1
       jmp      SHORT G_M000_IG61

G_M000_IG57:                ;; offset=0x0663
       vmovsd   xmm0, qword ptr [rbx+0x1E0]
       cmp      byte  ptr [rax+0x56], 0
       jne      SHORT G_M000_IG58
       mov      r10, gword ptr [rbp-0x160]
       cmp      byte  ptr [r10+0x56], 0
       je       SHORT G_M000_IG59

G_M000_IG58:                ;; offset=0x067E
       vmovsd   xmm1, qword ptr [reloc @RWD24]
       jmp      SHORT G_M000_IG60

G_M000_IG59:                ;; offset=0x0688
       vaddsd   xmm1, xmm8, xmm7
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD32]
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD40]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD48]

G_M000_IG60:                ;; offset=0x06B0
       vmulsd   xmm0, xmm0, xmm1
       vmulsd   xmm0, xmm9, xmm0

G_M000_IG61:                ;; offset=0x06B8
       vmulsd   xmm7, xmm6, xmm0
       mov      r11d, dword ptr [rbp-0x118]
       test     r11d, r11d
       mov      r11d, dword ptr [rbp-0x118]
       jne      SHORT G_M000_IG63

G_M000_IG62:                ;; offset=0x06CF
       mov      r10, gword ptr [rbp-0x160]
       jmp      G_M000_IG72

G_M000_IG63:                ;; offset=0x06DB
       cmp      byte  ptr [rbx+0x295], 0
       jne      SHORT G_M000_IG65

G_M000_IG64:                ;; offset=0x06E4
       mov      r10, gword ptr [rbp-0x160]
       jmp      G_M000_IG72

G_M000_IG65:                ;; offset=0x06F0
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm9, xmm0
       jp       SHORT G_M000_IG67
       jne      SHORT G_M000_IG67

G_M000_IG66:                ;; offset=0x06FC
       mov      r10, gword ptr [rbp-0x160]
       jmp      G_M000_IG72

G_M000_IG67:                ;; offset=0x0708
       mov      edx, dword ptr [rax+0x5C]
       mov      r10, gword ptr [rbp-0x160]
       mov      ecx, dword ptr [r10+0x5C]
       cmp      edx, ecx
       jl       G_M000_IG77

G_M000_IG68:                ;; offset=0x071E
       mov      ecx, dword ptr [r10+0x60]
       mov      r8d, dword ptr [rax+0x64]
       mov      r9d, dword ptr [r10+0x64]
       cmp      r8d, r9d
       jl       G_M000_IG78

G_M000_IG69:                ;; offset=0x0733
       mov      r9d, dword ptr [rax+0x50]
       mov      r15d, dword ptr [r10+0x50]
       cmp      r9d, r15d
       jg       G_M000_IG79

G_M000_IG70:                ;; offset=0x0744
       mov      rax, gword ptr [rbp-0x158]
       mov      r10, gword ptr [rbp-0x160]

G_M000_IG71:                ;; offset=0x0752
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
       mov      rax, gword ptr [rbp-0x158]
       mov      r10, gword ptr [rbp-0x160]
       mov      r11d, dword ptr [rbp-0x118]

G_M000_IG72:                ;; offset=0x0799
       cmp      gword ptr [rbx+0x80], 0
       jne      SHORT G_M000_IG73
       movzx    rcx, byte  ptr [rbx+0x2F0]
       test     ecx, ecx
       je       SHORT G_M000_IG74

G_M000_IG73:                ;; offset=0x07AE
       vmovsd   qword ptr [rsp+0x20], xmm6
       vmovsd   qword ptr [rsp+0x28], xmm7
       mov      rcx, rbx
       mov      rdx, rax
       mov      r8, r10
       mov      r9d, r11d
       call     [SpatialLab.Smoke.SmokeField:AdaptiveRate(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool,double,double):double:this]
       vmovaps  xmm7, xmm0
       mov      rax, gword ptr [rbp-0x158]
       mov      r10, gword ptr [rbp-0x160]
       mov      r11d, dword ptr [rbp-0x118]

G_M000_IG74:                ;; offset=0x07E5
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG75
       vmovsd   xmm0, qword ptr [rax+0x30]
       vsubsd   xmm0, xmm0, qword ptr [r10+0x30]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD56]
       vucomisd xmm0, qword ptr [reloc @RWD72]
       jbe      SHORT G_M000_IG75
       movzx    r9, byte  ptr [rax+0x58]
       mov      dword ptr [rbp-0x164], r9d
       mov      rcx, rax
       mov      rdx, r10
       mov      r8d, r11d
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       movzx    rcx, dword ptr [rbp-0x164]
       or       ecx, eax
       mov      rax, gword ptr [rbp-0x158]
       mov      byte  ptr [rax+0x58], cl
       mov      r10, gword ptr [rbp-0x160]
       movzx    r9, byte  ptr [r10+0x58]
       mov      dword ptr [rbp-0x164], r9d
       mov      rcx, r10
       mov      rdx, rax
       mov      r8d, dword ptr [rbp-0x118]
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       movzx    rcx, dword ptr [rbp-0x164]
       or       ecx, eax
       mov      r10, gword ptr [rbp-0x160]
       mov      byte  ptr [r10+0x58], cl
       mov      rax, gword ptr [rbp-0x158]

G_M000_IG75:                ;; offset=0x087E
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG76
       je       G_M000_IG81

G_M000_IG76:                ;; offset=0x088E
       add      rsi, 1
       jo       G_M000_IG144
       vmovsd   xmm0, qword ptr [rax+0x38]
       vsubsd   xmm0, xmm0, xmm7
       vmovsd   qword ptr [rax+0x38], xmm0
       vaddsd   xmm0, xmm7, qword ptr [r10+0x38]
       vmovsd   qword ptr [r10+0x38], xmm0
       mov      byte  ptr [r10+0x57], 1
       mov      byte  ptr [rax+0x57], 1
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       ja       SHORT G_M000_IG80
       mov      r10, rax
       jmp      SHORT G_M000_IG80

G_M000_IG77:                ;; offset=0x08CA
       mov      edx, ecx
       jmp      G_M000_IG68

G_M000_IG78:                ;; offset=0x08D1
       mov      r8d, r9d
       jmp      G_M000_IG69

G_M000_IG79:                ;; offset=0x08D9
       mov      rax, gword ptr [rbp-0x158]
       mov      r10, gword ptr [rbp-0x160]
       mov      r9d, r15d
       jmp      G_M000_IG71

G_M000_IG80:                ;; offset=0x08EF
       vandps   xmm7, xmm7, xmmword ptr [reloc @RWD80]
       vaddsd   xmm0, xmm7, qword ptr [r10+0x40]
       vmovsd   qword ptr [r10+0x40], xmm0
       vmovsd   xmm0, qword ptr [r10+0x48]
       vmovsd   xmm1, qword ptr [r10+0x10]
       vmulsd   xmm2, xmm6, qword ptr [reloc @RWD96]
       vdivsd   xmm1, xmm1, xmm2
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, xmm7
       vrangesd xmm2, xmm0, xmm1, 5
       vmovddup xmm6, qword ptr [reloc @RWD104]
       vfixupimmsd xmm0, xmm1, xmm6, 0
       vfixupimmsd xmm2, xmm0, xmm6, 0
       vmovsd   qword ptr [r10+0x48], xmm2

G_M000_IG81:                ;; offset=0x094E
       cmp      r14d, dword ptr [rdi+0x14]
       jne      G_M000_IG138

G_M000_IG82:                ;; offset=0x0958
       cmp      r12d, dword ptr [rdi+0x10]
       jae      G_M000_IG112
       mov      rdx, gword ptr [rdi+0x08]
       cmp      r12d, dword ptr [rdx+0x08]
       jae      G_M000_IG143
       lea      rcx, [r12+4*r12]
       lea      rdx, bword ptr [rdx+8*rcx+0x10]
       mov      rax, gword ptr [rdx]
       mov      gword ptr [rbp-0x158], rax
       mov      r10, gword ptr [rdx+0x08]
       mov      gword ptr [rbp-0x160], r10
       vmovsd   xmm6, qword ptr [rdx+0x10]
       vmovsd   xmm0, qword ptr [rdx+0x18]
       movzx    r11, byte  ptr [rdx+0x20]
       mov      dword ptr [rbp-0x118], r11d
       inc      r12d
       vmovsd   xmm1, qword ptr [rax+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG84
       jne      SHORT G_M000_IG84

G_M000_IG83:                ;; offset=0x09B8
       vmovsd   xmm1, qword ptr [r10+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG84
       je       SHORT G_M000_IG81

G_M000_IG84:                ;; offset=0x09CA
       vmovsd   xmm7, qword ptr [rax+0x30]
       vmovsd   xmm8, qword ptr [r10+0x30]
       vsubsd   xmm1, xmm7, xmm8
       vdivsd   xmm9, xmm1, xmm0
       test     r11d, r11d
       je       G_M000_IG57
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       G_M000_IG54
       jne      G_M000_IG54
       vmovsd   xmm7, qword ptr [rbx+0x1D8]
       jmp      G_M000_IG56

G_M000_IG85:                ;; offset=0x0A07
       mov      rcx, 0x7FF9E8D16658
       call     CORINFO_HELP_NEWSFAST
       mov      rdi, rax
       mov      dword ptr [rdi+0x18], -2
       mov      rcx, qword ptr GS:[0x0058]
       mov      rcx, qword ptr [rcx+0x40]
       add      rcx, 608
       mov      ecx, dword ptr [rcx+0x10]
       mov      dword ptr [rdi+0x1C], ecx
       lea      rcx, bword ptr [rdi+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, rdi
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp-0x138], rax

G_M000_IG86:                ;; offset=0x0A56
       mov      rcx, gword ptr [rbp-0x138]
       mov      r11, 0x7FF9E87C0198
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       G_M000_IG111
       lea      rdx, [rbp-0xC8]
       mov      rcx, gword ptr [rbp-0x138]
       mov      r11, 0x7FF9E87C01A0
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       mov      rdi, gword ptr [rbp-0xC8]
       mov      r14, gword ptr [rbp-0xC0]
       vmovsd   xmm6, qword ptr [rbp-0xB8]
       vmovsd   xmm0, qword ptr [rbp-0xB0]
       movzx    r12, byte  ptr [rbp-0xA8]
       vmovsd   xmm1, qword ptr [rdi+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG88
       jne      SHORT G_M000_IG88

G_M000_IG87:                ;; offset=0x0AC2
       vmovsd   xmm1, qword ptr [r14+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG88
       je       SHORT G_M000_IG86

G_M000_IG88:                ;; offset=0x0AD4
       vmovsd   xmm7, qword ptr [rdi+0x30]
       vmovsd   xmm8, qword ptr [r14+0x30]
       vsubsd   xmm1, xmm7, xmm8
       vdivsd   xmm9, xmm1, xmm0
       test     r12d, r12d
       je       G_M000_IG92
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG89
       jne      SHORT G_M000_IG89
       vmovsd   xmm7, qword ptr [rbx+0x1D8]
       jmp      SHORT G_M000_IG91

G_M000_IG89:                ;; offset=0x0B06
       mov      edx, dword ptr [rdi+0x5C]
       mov      ecx, dword ptr [rdi+0x60]
       mov      r8d, dword ptr [rdi+0x64]
       mov      r9d, dword ptr [rdi+0x50]
       mov      eax, r9d
       cmp      byte  ptr [rdi+0x54], 0
       je       SHORT G_M000_IG90
       mov      r9d, 1

G_M000_IG90:                ;; offset=0x0B23
       mov      dword ptr [rbp-0x128], edx
       mov      dword ptr [rbp-0x124], ecx
       mov      dword ptr [rbp-0x120], r8d
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       mov      r8d, eax
       call     [SpatialLab.Smoke.SmokeField:LocalRise(SpatialLab.Smoke.Site,int,int):double:this]
       vmovaps  xmm7, xmm0

G_M000_IG91:                ;; offset=0x0B4D
       vmulsd   xmm0, xmm7, qword ptr [rdi+0x30]
       vmovsd   xmm1, qword ptr [r14+0x30]
       vdivsd   xmm1, xmm1, qword ptr [reloc @RWD00]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD08]
       vdivsd   xmm0, xmm0, xmm1
       vmulsd   xmm1, xmm9, qword ptr [reloc @RWD16]
       vaddsd   xmm0, xmm0, xmm1
       jmp      SHORT G_M000_IG96

G_M000_IG92:                ;; offset=0x0B7A
       vmovsd   xmm0, qword ptr [rbx+0x1E0]
       cmp      byte  ptr [rdi+0x56], 0
       jne      SHORT G_M000_IG93
       cmp      byte  ptr [r14+0x56], 0
       je       SHORT G_M000_IG94

G_M000_IG93:                ;; offset=0x0B8E
       vmovsd   xmm1, qword ptr [reloc @RWD24]
       jmp      SHORT G_M000_IG95

G_M000_IG94:                ;; offset=0x0B98
       vaddsd   xmm1, xmm8, xmm7
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD32]
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD40]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD48]

G_M000_IG95:                ;; offset=0x0BC0
       vmulsd   xmm0, xmm0, xmm1
       vmulsd   xmm0, xmm9, xmm0

G_M000_IG96:                ;; offset=0x0BC8
       vmulsd   xmm7, xmm6, xmm0
       test     r12d, r12d
       je       SHORT G_M000_IG101
       cmp      byte  ptr [rbx+0x295], 0
       je       SHORT G_M000_IG101
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm9, xmm0
       jp       SHORT G_M000_IG97
       je       SHORT G_M000_IG101

G_M000_IG97:                ;; offset=0x0BE6
       mov      edx, dword ptr [rdi+0x5C]
       mov      ecx, dword ptr [r14+0x5C]
       cmp      edx, ecx
       jl       G_M000_IG106

G_M000_IG98:                ;; offset=0x0BF5
       mov      ecx, dword ptr [r14+0x60]
       mov      r8d, dword ptr [rdi+0x64]
       mov      eax, dword ptr [r14+0x64]
       cmp      r8d, eax
       jl       G_M000_IG107

G_M000_IG99:                ;; offset=0x0C0A
       mov      eax, dword ptr [rdi+0x50]
       mov      r10d, dword ptr [r14+0x50]
       cmp      eax, r10d
       jg       G_M000_IG108

G_M000_IG100:                ;; offset=0x0C1A
       mov      dword ptr [rbp-0x128], edx
       mov      dword ptr [rbp-0x124], ecx
       mov      dword ptr [rbp-0x120], r8d
       lea      rdx, [rbp-0x128]
       mov      rcx, rbx
       mov      r8d, eax
       call     [SpatialLab.Smoke.SmokeField:Mixing(SpatialLab.Smoke.Site,int):double:this]
       vmulsd   xmm0, xmm0, xmm6
       vmulsd   xmm0, xmm9, xmm0
       vaddsd   xmm7, xmm0, xmm7

G_M000_IG101:                ;; offset=0x0C4C
       cmp      gword ptr [rbx+0x80], 0
       jne      SHORT G_M000_IG102
       movzx    rcx, byte  ptr [rbx+0x2F0]
       test     ecx, ecx
       je       SHORT G_M000_IG103

G_M000_IG102:                ;; offset=0x0C61
       vmovsd   qword ptr [rsp+0x20], xmm6
       vmovsd   qword ptr [rsp+0x28], xmm7
       mov      rcx, rbx
       mov      rdx, rdi
       mov      r8, r14
       mov      r9d, r12d
       call     [SpatialLab.Smoke.SmokeField:AdaptiveRate(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool,double,double):double:this]
       vmovaps  xmm7, xmm0

G_M000_IG103:                ;; offset=0x0C83
       cmp      dword ptr [rbx+0x27C], 2
       jne      SHORT G_M000_IG104
       vmovsd   xmm0, qword ptr [rdi+0x30]
       vsubsd   xmm0, xmm0, qword ptr [r14+0x30]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD80]
       vucomisd xmm0, qword ptr [reloc @RWD72]
       jbe      SHORT G_M000_IG104
       movzx    rax, byte  ptr [rdi+0x58]
       mov      dword ptr [rbp-0x164], eax
       mov      rcx, rdi
       mov      rdx, r14
       mov      r8d, r12d
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       movzx    rcx, dword ptr [rbp-0x164]
       or       ecx, eax
       mov      byte  ptr [rdi+0x58], cl
       movzx    rax, byte  ptr [r14+0x58]
       mov      dword ptr [rbp-0x164], eax
       mov      rcx, r14
       mov      rdx, rdi
       mov      r8d, r12d
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       movzx    r12, dword ptr [rbp-0x164]
       or       eax, r12d
       mov      byte  ptr [r14+0x58], al

G_M000_IG104:                ;; offset=0x0CF7
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG105
       je       G_M000_IG86

G_M000_IG105:                ;; offset=0x0D07
       add      rsi, 1
       jo       G_M000_IG110
       vmovsd   xmm0, qword ptr [rdi+0x38]
       vsubsd   xmm0, xmm0, xmm7
       vmovsd   qword ptr [rdi+0x38], xmm0
       vaddsd   xmm0, xmm7, qword ptr [r14+0x38]
       vmovsd   qword ptr [r14+0x38], xmm0
       mov      byte  ptr [r14+0x57], 1
       mov      byte  ptr [rdi+0x57], 1
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       ja       SHORT G_M000_IG109
       mov      r14, rdi
       jmp      SHORT G_M000_IG109

G_M000_IG106:                ;; offset=0x0D43
       mov      edx, ecx
       jmp      G_M000_IG98

G_M000_IG107:                ;; offset=0x0D4A
       mov      r8d, eax
       jmp      G_M000_IG99

G_M000_IG108:                ;; offset=0x0D52
       mov      eax, r10d
       jmp      G_M000_IG100

G_M000_IG109:                ;; offset=0x0D5A
       vandps   xmm7, xmm7, xmmword ptr [reloc @RWD80]
       vaddsd   xmm0, xmm7, qword ptr [r14+0x40]
       vmovsd   qword ptr [r14+0x40], xmm0
       vmovsd   xmm0, qword ptr [r14+0x48]
       vmovsd   xmm1, qword ptr [r14+0x10]
       vmulsd   xmm2, xmm6, qword ptr [reloc @RWD96]
       vdivsd   xmm1, xmm1, xmm2
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, xmm7
       vrangesd xmm2, xmm0, xmm1, 5
       vmovddup xmm6, qword ptr [reloc @RWD104]
       vfixupimmsd xmm0, xmm1, xmm6, 0
       vfixupimmsd xmm2, xmm0, xmm6, 0
       vmovsd   qword ptr [r14+0x48], xmm2
       jmp      G_M000_IG86

G_M000_IG110:                ;; offset=0x0DBE
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG111:                ;; offset=0x0DC4
       mov      rcx, gword ptr [rbp-0x138]
       mov      r11, 0x7FF9E87C01A8
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG112:                ;; offset=0x0DD8
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG115

G_M000_IG113:                ;; offset=0x0DE1
       mov      gword ptr [rbp+0x10], rbx
       mov      rdi, gword ptr [rbx+0x98]
       cmp      dword ptr [rdi+0x08], 3
       jbe      G_M000_IG143
       add      rdi, 40
       mov      bword ptr [rbp-0x140], rdi
       mov      r14, qword ptr [rdi]
       lea      rcx, [rbp-0xF0]
       mov      rax, 0x7FFA95945F50

G_M000_IG114:                ;; offset=0x0E15
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0xF0]
       sub      rax, r13
       jo       G_M000_IG144
       add      rax, r14
       jo       G_M000_IG144
       mov      rdi, bword ptr [rbp-0x140]
       mov      qword ptr [rdi], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG140
       mov      rbx, gword ptr [rbp+0x10]

G_M000_IG115:                ;; offset=0x0E4B
       mov      gword ptr [rbp+0x10], rbx
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG118

G_M000_IG116:                ;; offset=0x0E58
       lea      rcx, [rbp-0xF8]
       mov      rax, 0x7FFA95945F50

G_M000_IG117:                ;; offset=0x0E69
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r13, qword ptr [rbp-0xF8]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       SHORT G_M000_IG119
       jmp      G_M000_IG141

G_M000_IG118:                ;; offset=0x0E80
       xor      r13d, r13d

G_M000_IG119:                ;; offset=0x0E83
       mov      rbx, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      r8d, dword ptr [rcx+0x10]
       xor      edx, edx
       mov      dword ptr [rcx+0x10], edx
       test     r8d, r8d
       jle      SHORT G_M000_IG121

G_M000_IG120:                ;; offset=0x0E9C
       mov      rcx, gword ptr [rcx+0x08]
       xor      edx, edx
       call     [System.Array:Clear(System.Array,int,int)]

G_M000_IG121:                ;; offset=0x0EA8
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG129

G_M000_IG122:                ;; offset=0x0EB5
       mov      rcx, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rcx+0x14]
       mov      r14, rcx
       xor      ecx, ecx
       xor      r12d, r12d
       jmp      SHORT G_M000_IG125

G_M000_IG123:                ;; offset=0x0EC6
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, gword ptr [rbp-0x150]
       call     CORINFO_HELP_ASSIGN_REF

G_M000_IG124:                ;; offset=0x0EE1
       cmp      edi, dword ptr [r14+0x14]
       jne      G_M000_IG138

G_M000_IG125:                ;; offset=0x0EEB
       cmp      r12d, dword ptr [r14+0x10]
       jae      SHORT G_M000_IG129

G_M000_IG126:                ;; offset=0x0EF1
       mov      rcx, gword ptr [r14+0x08]
       cmp      r12d, dword ptr [rcx+0x08]
       jae      G_M000_IG143
       mov      eax, r12d
       mov      rcx, gword ptr [rcx+8*rax+0x10]
       mov      rax, rcx
       inc      r12d
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG124

G_M000_IG127:                ;; offset=0x0F13
       mov      gword ptr [rbp-0x150], rax
       mov      rcx, rax
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG124
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       cmp      dword ptr [rdx+0x08], eax
       ja       SHORT G_M000_IG123

G_M000_IG128:                ;; offset=0x0F3A
       mov      rdx, gword ptr [rbp-0x150]
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      SHORT G_M000_IG124

G_M000_IG129:                ;; offset=0x0F49
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG132

G_M000_IG130:                ;; offset=0x0F52
       mov      gword ptr [rbp+0x10], rbx
       mov      r14, gword ptr [rbx+0x98]
       cmp      dword ptr [r14+0x08], 2
       jbe      G_M000_IG143
       add      r14, 32
       mov      bword ptr [rbp-0x148], r14
       mov      rdi, qword ptr [r14]
       lea      rcx, [rbp-0x100]
       mov      rax, 0x7FFA95945F50

G_M000_IG131:                ;; offset=0x0F87
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0x100]
       sub      rax, r13
       jo       G_M000_IG144
       add      rax, rdi
       jo       G_M000_IG144
       mov      r14, bword ptr [rbp-0x148]
       mov      qword ptr [r14], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG142
       mov      rbx, gword ptr [rbp+0x10]

G_M000_IG132:                ;; offset=0x0FBD
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       je       SHORT G_M000_IG136

G_M000_IG133:                ;; offset=0x0FC7
       mov      r15d, dword ptr [rbp-0x9C]
       cmp      r15d, 2
       je       SHORT G_M000_IG136
       mov      r14, gword ptr [rbx+0x20]
       mov      edi, dword ptr [r14+0x14]
       xor      r12d, r12d

G_M000_IG134:                ;; offset=0x0FDF
       cmp      r12d, dword ptr [r14+0x10]
       jae      G_M000_IG35

G_M000_IG135:                ;; offset=0x0FE9
       mov      rcx, gword ptr [r14+0x08]
       cmp      r12d, dword ptr [rcx+0x08]
       jae      G_M000_IG143
       mov      edx, r12d
       mov      rdx, gword ptr [rcx+8*rdx+0x10]
       mov      rsi, rdx
       inc      r12d
       mov      rcx, rbx
       mov      rdx, rsi
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      edi, dword ptr [r14+0x14]
       je       SHORT G_M000_IG134
       jmp      SHORT G_M000_IG138

G_M000_IG136:                ;; offset=0x1019
       mov      rax, rsi
       add      rax, qword ptr [rbx+0x1C0]
       jo       SHORT G_M000_IG144
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG137:                ;; offset=0x102C
       vmovaps  xmm6, xmmword ptr [rsp+0x150]
       vmovaps  xmm7, xmmword ptr [rsp+0x140]
       vmovaps  xmm8, xmmword ptr [rsp+0x130]
       vmovaps  xmm9, xmmword ptr [rsp+0x120]
       add      rsp, 360
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG138:                ;; offset=0x1060
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG139:                ;; offset=0x1067
       call     CORINFO_HELP_POLL_GC
       mov      r13, rbx
       jmp      G_M000_IG40

G_M000_IG140:                ;; offset=0x1074
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x10]
       jmp      G_M000_IG115

G_M000_IG141:                ;; offset=0x1082
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG119

G_M000_IG142:                ;; offset=0x108C
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x10]
       jmp      G_M000_IG132

G_M000_IG143:                ;; offset=0x109A
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG144:                ;; offset=0x10A0
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG145:                ;; offset=0x10A6
       sub      rsp, 56
       vzeroupper

G_M000_IG146:                ;; offset=0x10AD
       cmp      gword ptr [rbp-0x138], 0
       je       SHORT G_M000_IG147
       mov      rcx, gword ptr [rbp-0x138]
       mov      r11, 0x7FF9E87C01A8
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG147:                ;; offset=0x10CB
       nop

G_M000_IG148:                ;; offset=0x10CC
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

; Total bytes of code 4305
