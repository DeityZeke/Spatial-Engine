; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; fully interruptible
; No PGO data
; 10 inlinees with PGO data; 88 single block inlinees; 9 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     r15
       push     r14
       push     r13
       push     r12
       push     rdi
       push     rsi
       push     rbp
       push     rbx
       sub      rsp, 280
       vzeroupper
       vmovaps  xmmword ptr [rsp+0x100], xmm6
       vmovaps  xmmword ptr [rsp+0xF0], xmm7
       vmovaps  xmmword ptr [rsp+0xE0], xmm8
       vmovaps  xmmword ptr [rsp+0xD0], xmm9
       xor      eax, eax
       mov      qword ptr [rsp+0x78], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqa32 xmmword ptr [rsp+0x80], xmm4
       mov      qword ptr [rsp+0x90], rax
       mov      rbx, rcx

G_M000_IG02:                ;; offset=0x0054
       mov      rsi, gword ptr [rbx+0x10]
       mov      ecx, dword ptr [rsi+0x14]
       xor      edi, edi
       align    [0 bytes for IG03]

G_M000_IG03:                ;; offset=0x005D
       cmp      edi, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG05

G_M000_IG04:                ;; offset=0x0062
       mov      rcx, gword ptr [rsi+0x08]
       cmp      edi, dword ptr [rcx+0x08]
       jae      G_M000_IG116
       mov      eax, edi
       mov      rbp, gword ptr [rcx+8*rax+0x10]
       inc      edi
       mov      byte  ptr [rbp+0x59], 0
       jmp      SHORT G_M000_IG03

G_M000_IG05:                ;; offset=0x007E
       xor      esi, esi
       jmp      G_M000_IG25

G_M000_IG06:                ;; offset=0x0085
       mov      rdi, gword ptr [rbx+0x78]
       mov      rax, gword ptr [rdi+0x28]
       test     rax, rax
       jne      SHORT G_M000_IG08

G_M000_IG07:                ;; offset=0x0092
       mov      rcx, 0x7FF9E8D53F10
       call     CORINFO_HELP_NEWSFAST
       mov      rbp, rax
       lea      rcx, bword ptr [rbp+0x08]
       mov      rdx, rdi
       call     CORINFO_HELP_ASSIGN_REF
       lea      rcx, bword ptr [rdi+0x28]
       mov      rdx, rbp
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, rbp

G_M000_IG08:                ;; offset=0x00BF
       mov      rcx, gword ptr [rax+0x08]
       lea      rdx, [rsp+0x98]
       mov      dword ptr [rsp+0xC8], esi
       mov      r8d, esi
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.SortedList`2[int,System.ValueTuple`2[SpatialLab.Smoke.Site,double]]:GetValueAtIndex(int):System.ValueTuple`2[SpatialLab.Smoke.Site,double]:this]
       mov      edi, dword ptr [rsp+0xA0]
       mov      ebp, dword ptr [rsp+0xA4]
       mov      r14d, dword ptr [rsp+0xA8]
       vmovsd   xmm0, qword ptr [rsp+0x98]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG09
       je       G_M000_IG24

G_M000_IG09:                ;; offset=0x010B
       mov      r15d, edi
       mov      r13d, ebp
       mov      r12d, r14d
       mov      edx, r15d
       and      edx, -16
       mov      ecx, r13d
       and      ecx, -16
       mov      eax, r12d
       and      eax, -16
       mov      dword ptr [rsp+0x58], edx
       mov      dword ptr [rsp+0x5C], ecx
       mov      dword ptr [rsp+0x60], eax
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      dword ptr [rsp+0x58], r15d
       mov      dword ptr [rsp+0x5C], r13d
       mov      dword ptr [rsp+0x60], r12d
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       test     rax, rax
       je       SHORT G_M000_IG13
       cmp      byte  ptr [rax+0x55], 0
       jne      SHORT G_M000_IG13

G_M000_IG10:                ;; offset=0x0168
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG12

G_M000_IG11:                ;; offset=0x016E
       mov      rcx, rbx
       mov      rdx, rax
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      dword ptr [rsp+0x58], edi
       mov      dword ptr [rsp+0x5C], ebp
       mov      dword ptr [rsp+0x60], r14d
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       cmp      dword ptr [rax+0x50], 1
       jg       SHORT G_M000_IG11

G_M000_IG12:                ;; offset=0x019B
       mov      byte  ptr [rax+0x59], 1

G_M000_IG13:                ;; offset=0x019F
       cmp      dword ptr [rbx+0x238], 3
       jne      G_M000_IG24
       mov      r15d, -4

G_M000_IG14:                ;; offset=0x01B2
       mov      r13d, -4
       mov      r12d, edi
       add      r12d, r15d
       jo       G_M000_IG117

G_M000_IG15:                ;; offset=0x01C4
       mov      eax, -4
       mov      r8d, ebp
       add      r8d, r13d
       jo       G_M000_IG117
       mov      dword ptr [rsp+0x54], r8d

G_M000_IG16:                ;; offset=0x01DA
       mov      r10d, r12d
       mov      r9d, r8d
       mov      dword ptr [rsp+0xC4], eax
       mov      r11d, r14d
       add      r11d, eax
       jo       G_M000_IG117
       mov      dword ptr [rsp+0x74], r10d
       mov      dword ptr [rsp+0x70], r9d
       mov      dword ptr [rsp+0x6C], r11d
       mov      edx, r10d
       and      edx, -16
       mov      ecx, r9d
       and      ecx, -16
       mov      esi, r11d
       and      esi, -16
       mov      dword ptr [rsp+0x58], edx
       mov      dword ptr [rsp+0x5C], ecx
       mov      dword ptr [rsp+0x60], esi
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      esi, dword ptr [rsp+0x74]
       mov      dword ptr [rsp+0x58], esi
       mov      eax, dword ptr [rsp+0x70]
       mov      dword ptr [rsp+0x5C], eax
       mov      r8d, dword ptr [rsp+0x6C]
       mov      dword ptr [rsp+0x60], r8d
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       test     rax, rax
       je       SHORT G_M000_IG21

G_M000_IG17:                ;; offset=0x025B
       cmp      byte  ptr [rax+0x55], 0
       jne      SHORT G_M000_IG21

G_M000_IG18:                ;; offset=0x0261
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG20

G_M000_IG19:                ;; offset=0x0267
       mov      rcx, rbx
       mov      rdx, rax
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      dword ptr [rsp+0x58], esi
       mov      eax, dword ptr [rsp+0x70]
       mov      dword ptr [rsp+0x5C], eax
       mov      r8d, dword ptr [rsp+0x6C]
       mov      dword ptr [rsp+0x60], r8d
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       cmp      dword ptr [rax+0x50], 1
       jg       SHORT G_M000_IG19

G_M000_IG20:                ;; offset=0x029D
       mov      byte  ptr [rax+0x59], 1

G_M000_IG21:                ;; offset=0x02A1
       mov      esi, dword ptr [rsp+0xC4]
       add      esi, 4
       cmp      esi, 4
       mov      eax, esi
       mov      r8d, dword ptr [rsp+0x54]
       jle      G_M000_IG16

G_M000_IG22:                ;; offset=0x02BB
       add      r13d, 4
       cmp      r13d, 4
       jle      G_M000_IG15

G_M000_IG23:                ;; offset=0x02C9
       add      r15d, 4
       cmp      r15d, 4
       jle      G_M000_IG14

G_M000_IG24:                ;; offset=0x02D7
       mov      esi, dword ptr [rsp+0xC8]
       add      esi, 1
       jo       G_M000_IG117

G_M000_IG25:                ;; offset=0x02E7
       mov      rcx, gword ptr [rbx+0x78]
       cmp      esi, dword ptr [rcx+0x30]
       jl       G_M000_IG06

G_M000_IG26:                ;; offset=0x02F4
       cmp      dword ptr [rbx+0x230], 16
       jle      G_M000_IG34

G_M000_IG27:                ;; offset=0x0301
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      ecx, ecx
       xor      ebp, ebp
       jmp      G_M000_IG31
       align    [0 bytes for IG41]

G_M000_IG28:                ;; offset=0x031A
       xor      r15d, r15d

G_M000_IG29:                ;; offset=0x031D
       lea      rcx, bword ptr [r14+0x5C]
       mov      r9d, dword ptr [r14+0x50]
       lea      rdx, [rsp+0xB0]
       mov      r8d, r15d
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       mov      edx, dword ptr [rsp+0xB0]
       and      edx, -16
       mov      ecx, dword ptr [rsp+0xB4]
       and      ecx, -16
       mov      eax, dword ptr [rsp+0xB8]
       and      eax, -16
       mov      dword ptr [rsp+0x58], edx
       mov      dword ptr [rsp+0x5C], ecx
       mov      dword ptr [rsp+0x60], eax
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r14+0x5C]
       lea      rdx, [rsp+0xB0]
       mov      r8d, r15d
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       mov      edx, dword ptr [rsp+0xB0]
       and      edx, -16
       mov      ecx, dword ptr [rsp+0xB4]
       and      ecx, -16
       mov      eax, dword ptr [rsp+0xB8]
       and      eax, -16
       mov      dword ptr [rsp+0x58], edx
       mov      dword ptr [rsp+0x5C], ecx
       mov      dword ptr [rsp+0x60], eax
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       inc      r15d
       cmp      r15d, 3
       jl       G_M000_IG29

G_M000_IG30:                ;; offset=0x03CE
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG111

G_M000_IG31:                ;; offset=0x03D7
       cmp      ebp, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG34

G_M000_IG32:                ;; offset=0x03DC
       mov      rcx, gword ptr [rsi+0x08]
       cmp      ebp, dword ptr [rcx+0x08]
       jae      G_M000_IG116
       mov      r9d, ebp
       mov      rcx, gword ptr [rcx+8*r9+0x10]
       mov      r14, rcx
       inc      ebp
       vmovsd   xmm0, qword ptr [r14+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       G_M000_IG28
       jne      G_M000_IG28

G_M000_IG33:                ;; offset=0x0410
       cmp      byte  ptr [r14+0x59], 0
       je       SHORT G_M000_IG30
       jmp      G_M000_IG28

G_M000_IG34:                ;; offset=0x041C
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:PinOpenings():this]
       xor      r14d, r14d
       jmp      SHORT G_M000_IG36

G_M000_IG35:                ;; offset=0x042A
       add      r14d, 1
       jo       G_M000_IG117

G_M000_IG36:                ;; offset=0x0434
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      gword ptr [rsp+0x160], rbx
       cmp      byte  ptr [rbx+0x250], 0
       je       SHORT G_M000_IG39

G_M000_IG37:                ;; offset=0x044E
       lea      rcx, [rsp+0x90]
       mov      rax, 0x7FFA95945F50

G_M000_IG38:                ;; offset=0x0460
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rbx, qword ptr [rsp+0x90]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG112
       mov      r15, rbx
       jmp      SHORT G_M000_IG40

G_M000_IG39:                ;; offset=0x047C
       xor      edx, edx
       xor      r15d, r15d

G_M000_IG40:                ;; offset=0x0481
       mov      rbx, gword ptr [rsp+0x160]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edx, dword ptr [rsi+0x14]
       xor      ebp, ebp

G_M000_IG41:                ;; offset=0x0492
       cmp      ebp, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG45

G_M000_IG42:                ;; offset=0x0497
       mov      rdx, gword ptr [rsi+0x08]
       cmp      ebp, dword ptr [rdx+0x08]
       jae      G_M000_IG116
       mov      ecx, ebp
       mov      rdx, gword ptr [rdx+8*rcx+0x10]
       mov      r13, rdx
       inc      ebp
       vmovsd   xmm0, qword ptr [r13+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r13+0x18]
       vmovsd   qword ptr [r13+0x30], xmm0
       xor      edx, edx
       mov      qword ptr [r13+0x48], rdx

G_M000_IG43:                ;; offset=0x04C8
       mov      qword ptr [r13+0x40], rdx

G_M000_IG44:                ;; offset=0x04CC
       mov      qword ptr [r13+0x38], rdx
       mov      byte  ptr [r13+0x5A], 0
       mov      word  ptr [r13+0x57], 0
       jmp      SHORT G_M000_IG41

G_M000_IG45:                ;; offset=0x04DE
       xor      edx, edx
       mov      qword ptr [rbx+0x118], rdx

G_M000_IG46:                ;; offset=0x04E7
       mov      qword ptr [rbx+0x110], rdx

G_M000_IG47:                ;; offset=0x04EE
       mov      qword ptr [rbx+0x108], rdx

G_M000_IG48:                ;; offset=0x04F5
       mov      qword ptr [rbx+0x100], rdx

G_M000_IG49:                ;; offset=0x04FC
       mov      qword ptr [rbx+0xF8], rdx

G_M000_IG50:                ;; offset=0x0503
       mov      qword ptr [rbx+0xF0], rdx

G_M000_IG51:                ;; offset=0x050A
       mov      qword ptr [rbx+0xE8], rdx

G_M000_IG52:                ;; offset=0x0511
       mov      qword ptr [rbx+0xE0], rdx
       mov      rdx, qword ptr [rbx+0x1B0]
       mov      rsi, gword ptr [rbx+0x28]
       movsxd   rcx, dword ptr [rsi+0x10]
       add      rdx, rcx
       jo       G_M000_IG117
       mov      qword ptr [rbx+0x1B0], rdx
       xor      r12d, r12d
       mov      edi, dword ptr [rsi+0x14]
       xor      ebp, ebp

G_M000_IG53:                ;; offset=0x053F
       cmp      ebp, dword ptr [rsi+0x10]
       jae      G_M000_IG85

G_M000_IG54:                ;; offset=0x0548
       mov      rdx, gword ptr [rsi+0x08]
       cmp      ebp, dword ptr [rdx+0x08]
       jae      G_M000_IG116
       lea      rcx, [rbp+4*rbp]
       lea      rdx, bword ptr [rdx+8*rcx+0x10]
       mov      r13, gword ptr [rdx]
       mov      rax, gword ptr [rdx+0x08]
       mov      gword ptr [rsp+0x38], rax
       vmovsd   xmm6, qword ptr [rdx+0x10]
       vmovsd   xmm0, qword ptr [rdx+0x18]
       movzx    r10, byte  ptr [rdx+0x20]
       mov      dword ptr [rsp+0x68], r10d
       inc      ebp
       vmovsd   xmm1, qword ptr [r13+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG56
       jne      SHORT G_M000_IG56

G_M000_IG55:                ;; offset=0x0593
       vmovsd   xmm1, qword ptr [rax+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG56
       je       G_M000_IG84

G_M000_IG56:                ;; offset=0x05A8
       vmovsd   xmm7, qword ptr [r13+0x30]
       vmovsd   xmm8, qword ptr [rax+0x30]
       vsubsd   xmm1, xmm7, xmm8
       vdivsd   xmm9, xmm1, xmm0
       test     r10d, r10d
       je       G_M000_IG60
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG57
       jne      SHORT G_M000_IG57
       vmovsd   xmm7, qword ptr [rbx+0x1C0]
       jmp      SHORT G_M000_IG59

G_M000_IG57:                ;; offset=0x05DA
       mov      edx, dword ptr [r13+0x5C]
       mov      ecx, dword ptr [r13+0x60]
       mov      r8d, dword ptr [r13+0x64]
       mov      r9d, dword ptr [r13+0x50]
       mov      r11d, r9d
       cmp      byte  ptr [r13+0x54], 0
       je       SHORT G_M000_IG58
       mov      r9d, 1

G_M000_IG58:                ;; offset=0x05FA
       mov      dword ptr [rsp+0x58], edx
       mov      dword ptr [rsp+0x5C], ecx
       mov      dword ptr [rsp+0x60], r8d
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       mov      r8d, r11d
       call     [SpatialLab.Smoke.SmokeField:LocalRise(SpatialLab.Smoke.Site,int,int):double:this]
       vmovaps  xmm7, xmm0

G_M000_IG59:                ;; offset=0x061C
       vmulsd   xmm0, xmm7, qword ptr [r13+0x30]
       mov      rax, gword ptr [rsp+0x38]
       vmovsd   xmm1, qword ptr [rax+0x30]
       vdivsd   xmm1, xmm1, qword ptr [reloc @RWD00]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD08]
       vdivsd   xmm0, xmm0, xmm1
       vmulsd   xmm1, xmm9, qword ptr [reloc @RWD16]
       vaddsd   xmm0, xmm0, xmm1
       jmp      SHORT G_M000_IG64

G_M000_IG60:                ;; offset=0x064E
       vmovsd   xmm0, qword ptr [rbx+0x1C8]
       cmp      byte  ptr [r13+0x56], 0
       jne      SHORT G_M000_IG61
       mov      rax, gword ptr [rsp+0x38]
       cmp      byte  ptr [rax+0x56], 0
       je       SHORT G_M000_IG62

G_M000_IG61:                ;; offset=0x0667
       vmovsd   xmm1, qword ptr [reloc @RWD24]
       jmp      SHORT G_M000_IG63

G_M000_IG62:                ;; offset=0x0671
       vaddsd   xmm1, xmm8, xmm7
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD32]
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD40]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD48]

G_M000_IG63:                ;; offset=0x0699
       vmulsd   xmm0, xmm0, xmm1
       vmulsd   xmm0, xmm9, xmm0

G_M000_IG64:                ;; offset=0x06A1
       vmulsd   xmm7, xmm6, xmm0
       mov      r10d, dword ptr [rsp+0x68]
       test     r10d, r10d
       mov      r10d, dword ptr [rsp+0x68]
       jne      SHORT G_M000_IG66

G_M000_IG65:                ;; offset=0x06B4
       mov      rax, gword ptr [rsp+0x38]
       jmp      G_M000_IG75

G_M000_IG66:                ;; offset=0x06BE
       cmp      byte  ptr [rbx+0x251], 0
       jne      SHORT G_M000_IG68

G_M000_IG67:                ;; offset=0x06C7
       mov      rax, gword ptr [rsp+0x38]
       jmp      G_M000_IG75

G_M000_IG68:                ;; offset=0x06D1
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm9, xmm0
       jp       SHORT G_M000_IG70
       jne      SHORT G_M000_IG70

G_M000_IG69:                ;; offset=0x06DD
       mov      rax, gword ptr [rsp+0x38]
       jmp      SHORT G_M000_IG75

G_M000_IG70:                ;; offset=0x06E4
       mov      edx, dword ptr [r13+0x5C]
       mov      rax, gword ptr [rsp+0x38]
       mov      ecx, dword ptr [rax+0x5C]
       cmp      edx, ecx
       jl       G_M000_IG80

G_M000_IG71:                ;; offset=0x06F8
       mov      ecx, dword ptr [rax+0x60]
       mov      r8d, dword ptr [r13+0x64]
       mov      r9d, dword ptr [rax+0x64]
       cmp      r8d, r9d
       jl       G_M000_IG81

G_M000_IG72:                ;; offset=0x070C
       mov      r9d, dword ptr [r13+0x50]
       mov      r11d, dword ptr [rax+0x50]
       cmp      r9d, r11d
       jg       G_M000_IG82

G_M000_IG73:                ;; offset=0x071D
       mov      rax, gword ptr [rsp+0x38]

G_M000_IG74:                ;; offset=0x0722
       mov      dword ptr [rsp+0x58], edx
       mov      dword ptr [rsp+0x5C], ecx
       mov      dword ptr [rsp+0x60], r8d
       lea      rdx, [rsp+0x58]
       mov      rcx, rbx
       mov      r8d, r9d
       call     [SpatialLab.Smoke.SmokeField:Mixing(SpatialLab.Smoke.Site,int):double:this]
       vmulsd   xmm0, xmm0, xmm6
       vmulsd   xmm0, xmm9, xmm0
       vaddsd   xmm7, xmm0, xmm7
       mov      rax, gword ptr [rsp+0x38]
       mov      r10d, dword ptr [rsp+0x68]

G_M000_IG75:                ;; offset=0x0756
       cmp      gword ptr [rbx+0x70], 0
       jne      SHORT G_M000_IG76
       movzx    rcx, byte  ptr [rbx+0x2B0]
       test     ecx, ecx
       je       SHORT G_M000_IG77

G_M000_IG76:                ;; offset=0x0768
       vmovsd   qword ptr [rsp+0x20], xmm6
       vmovsd   qword ptr [rsp+0x28], xmm7
       mov      rcx, rbx
       mov      rdx, r13
       mov      r8, rax
       mov      r9d, r10d
       call     [SpatialLab.Smoke.SmokeField:AdaptiveRate(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool,double,double):double:this]
       vmovaps  xmm7, xmm0
       mov      rax, gword ptr [rsp+0x38]
       mov      r10d, dword ptr [rsp+0x68]

G_M000_IG77:                ;; offset=0x0794
       cmp      dword ptr [rbx+0x238], 2
       jne      G_M000_IG78
       vmovsd   xmm0, qword ptr [r13+0x30]
       vsubsd   xmm0, xmm0, qword ptr [rax+0x30]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD56]
       vucomisd xmm0, qword ptr [reloc @RWD72]
       jbe      SHORT G_M000_IG78
       movzx    r9, byte  ptr [r13+0x58]
       mov      dword ptr [rsp+0xCC], r9d
       mov      rcx, r13
       mov      rdx, rax
       mov      r8d, r10d
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       movzx    rcx, dword ptr [rsp+0xCC]
       or       ecx, eax
       mov      byte  ptr [r13+0x58], cl
       mov      rax, gword ptr [rsp+0x38]
       movzx    r10, byte  ptr [rax+0x58]
       mov      dword ptr [rsp+0xCC], r10d
       mov      rcx, rax
       mov      rdx, r13
       mov      r8d, dword ptr [rsp+0x68]
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       movzx    rcx, dword ptr [rsp+0xCC]
       or       ecx, eax
       mov      rax, gword ptr [rsp+0x38]
       mov      byte  ptr [rax+0x58], cl

G_M000_IG78:                ;; offset=0x081D
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG79
       je       G_M000_IG84

G_M000_IG79:                ;; offset=0x082D
       add      r12, 1
       jo       G_M000_IG117
       vmovsd   xmm0, qword ptr [r13+0x38]
       vsubsd   xmm0, xmm0, xmm7
       vmovsd   qword ptr [r13+0x38], xmm0
       vaddsd   xmm0, xmm7, qword ptr [rax+0x38]
       vmovsd   qword ptr [rax+0x38], xmm0
       mov      byte  ptr [rax+0x57], 1
       mov      byte  ptr [r13+0x57], 1
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       ja       SHORT G_M000_IG83
       mov      rax, r13
       jmp      SHORT G_M000_IG83

G_M000_IG80:                ;; offset=0x0869
       mov      edx, ecx
       jmp      G_M000_IG71

G_M000_IG81:                ;; offset=0x0870
       mov      r8d, r9d
       jmp      G_M000_IG72

G_M000_IG82:                ;; offset=0x0878
       mov      rax, gword ptr [rsp+0x38]
       mov      r9d, r11d
       jmp      G_M000_IG74

G_M000_IG83:                ;; offset=0x0885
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

G_M000_IG84:                ;; offset=0x08DF
       cmp      edi, dword ptr [rsi+0x14]
       je       G_M000_IG53
       jmp      G_M000_IG111

G_M000_IG85:                ;; offset=0x08ED
       cmp      byte  ptr [rbx+0x250], 0
       je       SHORT G_M000_IG88

G_M000_IG86:                ;; offset=0x08F6
       mov      gword ptr [rsp+0x160], rbx
       mov      rsi, gword ptr [rbx+0x88]
       cmp      dword ptr [rsi+0x08], 3
       jbe      G_M000_IG116
       add      rsi, 40
       mov      bword ptr [rsp+0x48], rsi
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rsp+0x88]
       mov      rax, 0x7FFA95945F50

G_M000_IG87:                ;; offset=0x092D
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rsp+0x88]
       sub      rax, r15
       jo       G_M000_IG117
       add      rax, rdi
       jo       G_M000_IG117
       mov      rsi, bword ptr [rsp+0x48]
       mov      qword ptr [rsi], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG113
       mov      rbx, gword ptr [rsp+0x160]

G_M000_IG88:                ;; offset=0x0966
       mov      gword ptr [rsp+0x160], rbx
       cmp      byte  ptr [rbx+0x250], 0
       je       SHORT G_M000_IG91

G_M000_IG89:                ;; offset=0x0977
       lea      rcx, [rsp+0x80]
       mov      rax, 0x7FFA95945F50

G_M000_IG90:                ;; offset=0x0989
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r15, qword ptr [rsp+0x80]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       SHORT G_M000_IG92
       jmp      G_M000_IG114

G_M000_IG91:                ;; offset=0x09A1
       xor      r15d, r15d

G_M000_IG92:                ;; offset=0x09A4
       mov      rbx, gword ptr [rsp+0x160]
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      r8d, dword ptr [rcx+0x10]
       xor      edx, edx
       mov      dword ptr [rcx+0x10], edx
       test     r8d, r8d
       jle      SHORT G_M000_IG94

G_M000_IG93:                ;; offset=0x09C1
       mov      rcx, gword ptr [rcx+0x08]
       xor      edx, edx
       call     [System.Array:Clear(System.Array,int,int)]

G_M000_IG94:                ;; offset=0x09CD
       cmp      dword ptr [rbx+0x238], 2
       jne      SHORT G_M000_IG102

G_M000_IG95:                ;; offset=0x09D6
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      ebp, ebp
       jmp      SHORT G_M000_IG98

G_M000_IG96:                ;; offset=0x09E1
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r13
       call     CORINFO_HELP_ASSIGN_REF

G_M000_IG97:                ;; offset=0x09F8
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG111

G_M000_IG98:                ;; offset=0x0A01
       cmp      ebp, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG102

G_M000_IG99:                ;; offset=0x0A06
       mov      rcx, gword ptr [rsi+0x08]
       cmp      ebp, dword ptr [rcx+0x08]
       jae      G_M000_IG116
       mov      eax, ebp
       mov      r13, gword ptr [rcx+8*rax+0x10]
       inc      ebp
       cmp      dword ptr [r13+0x50], 1
       jle      SHORT G_M000_IG97

G_M000_IG100:                ;; offset=0x0A23
       mov      rcx, r13
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG97
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       cmp      dword ptr [rdx+0x08], eax
       ja       SHORT G_M000_IG96

G_M000_IG101:                ;; offset=0x0A43
       mov      rdx, r13
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      SHORT G_M000_IG97

G_M000_IG102:                ;; offset=0x0A4E
       cmp      byte  ptr [rbx+0x250], 0
       je       SHORT G_M000_IG105

G_M000_IG103:                ;; offset=0x0A57
       mov      gword ptr [rsp+0x160], rbx
       mov      rsi, gword ptr [rbx+0x88]
       cmp      dword ptr [rsi+0x08], 2
       jbe      G_M000_IG116
       add      rsi, 32
       mov      bword ptr [rsp+0x40], rsi
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rsp+0x78]
       mov      rax, 0x7FFA95945F50

G_M000_IG104:                ;; offset=0x0A8B
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rsp+0x78]
       sub      rax, r15
       jo       G_M000_IG117
       add      rax, rdi
       jo       G_M000_IG117
       mov      rsi, bword ptr [rsp+0x40]
       mov      qword ptr [rsi], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG115
       mov      rbx, gword ptr [rsp+0x160]

G_M000_IG105:                ;; offset=0x0AC1
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       je       SHORT G_M000_IG109

G_M000_IG106:                ;; offset=0x0ACB
       cmp      r14d, 2
       je       SHORT G_M000_IG109
       mov      rsi, gword ptr [rbx+0x20]
       mov      edi, dword ptr [rsi+0x14]
       xor      ebp, ebp

G_M000_IG107:                ;; offset=0x0ADA
       cmp      ebp, dword ptr [rsi+0x10]
       jae      G_M000_IG35

G_M000_IG108:                ;; offset=0x0AE3
       mov      rcx, gword ptr [rsi+0x08]
       cmp      ebp, dword ptr [rcx+0x08]
       jae      G_M000_IG116
       mov      edx, ebp
       mov      r13, gword ptr [rcx+8*rdx+0x10]
       inc      ebp
       mov      rcx, rbx
       mov      rdx, r13
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      edi, dword ptr [rsi+0x14]
       je       SHORT G_M000_IG107
       jmp      SHORT G_M000_IG111

G_M000_IG109:                ;; offset=0x0B0C
       mov      rax, r12
       add      rax, qword ptr [rbx+0x1A8]
       jo       G_M000_IG117
       mov      qword ptr [rbx+0x1A8], rax

G_M000_IG110:                ;; offset=0x0B23
       vmovaps  xmm6, xmmword ptr [rsp+0x100]
       vmovaps  xmm7, xmmword ptr [rsp+0xF0]
       vmovaps  xmm8, xmmword ptr [rsp+0xE0]
       vmovaps  xmm9, xmmword ptr [rsp+0xD0]
       add      rsp, 280
       pop      rbx
       pop      rbp
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       ret

G_M000_IG111:                ;; offset=0x0B57
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG112:                ;; offset=0x0B5E
       call     CORINFO_HELP_POLL_GC
       mov      r15, rbx
       jmp      G_M000_IG40

G_M000_IG113:                ;; offset=0x0B6B
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rsp+0x160]
       jmp      G_M000_IG88

G_M000_IG114:                ;; offset=0x0B7D
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG92

G_M000_IG115:                ;; offset=0x0B87
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rsp+0x160]
       jmp      G_M000_IG105

G_M000_IG116:                ;; offset=0x0B99
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG117:                ;; offset=0x0B9F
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

; Total bytes of code 2981
