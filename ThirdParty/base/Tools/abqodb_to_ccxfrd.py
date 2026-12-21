# ============================================
# Abaqus CAE script for transfering Abaqus .odb file to Calculix .frd format
# 
# This script is licensed under GNU General Public License (GPL), version 3
#
# ------------------------------------
# Copyright (c) 2025
#
# Dr. Chang-Wei Huang
# Professor, 
# Department of Civil Engineering, 
# Chung Yuan Christian University
# Taiwan
#
# Dr. Shen-Yeh Chen
# President,
# SmartDO/FEA-Opt Technology Co. Ltd
# Taiwan
# 
# ------------------------------------
# 2025/11/28 
#
# ============================================
from odbAccess import openOdb
from abaqusConstants import *
from time import strftime
import sys

# === USER SETTINGS ===
odb_path = 'Analysis-1.odb'
# Use the last parameter if it is odb file name
if sys.argv[-1].endswith(".odb") :
    odb_path = sys.argv[-1]  # replace default file name
output_frd_path = odb_path[:-4] + '.frd'

# === ELEMENT TYPE MAPPING ===
element_type_map = {
    'C3D8': 1, 'C3D8R': 1,
    'C3D4': 3, 'C3D10': 6, 'C3D20': 4,
    'C3D6': 2, 'C3D15': 5,
    'C3D3': 3, 'C3D10M': 6, 'C3D20R': 4,
}

ictype_map = {
    'STATIC': 0,
    'DYNAMIC': 1,
    'FREQUENCY': 2,
    'BUCKLE': 3
}

# === OPEN ODB ===
print(f"Opening ODB: {odb_path}", file=sys.__stdout__)
odb = openOdb(odb_path)
instance = list(odb.rootAssembly.instances.values())[0]

nodes = instance.nodes
nnodes = len(nodes)

elements = instance.elements
nelements = len(elements)
# === COLLECT NODE/ELEMENT DATA ===
node_coords = {n.label: n.coordinates for n in nodes}
element_connectivity = {e.label: list(e.connectivity) for e in elements}
element_types = {e.label: e.type for e in elements}

# === BEGIN WRITING ===
with open(output_frd_path, 'w') as frd:
    frd.write(f"    1C\n")
    frd.write(f"    1U{odb.analysisTitle}\n")
    frd.write(f"    1UDATE              {strftime('%d.%B.%Y')}\n")
    frd.write(f"    1UTIME              {strftime('%H:%M:%S')}\n")
    frd.write(f"    1U\n")

    # --- NODE BLOCK (2C) ---
    print(f"Writing node block", file=sys.__stdout__)
    frd.write(f"    2C                  {nnodes:12d}                                     1\n")
    for nid, xyz in sorted(node_coords.items()):
#        frd.write("    2C\n")
        frd.write(f" -1{nid:10d}{xyz[0]:12.5E}{xyz[1]:12.5E}{xyz[2]:12.5E}\n")
    frd.write(" -3\n")

    # --- ELEMENT BLOCK (3C) ---
    print(f"Writing element block", file=sys.__stdout__)
    frd.write(f"    3C                  {nelements:12d}                                     1\n")
    for eid in sorted(element_connectivity):
        # Short Format:(1X,'-1',I5,3I5)
        # Long Format:(1X,'-1',I10,3I5)
        # Values: KEY, ELEMENT, TYPE, GROUP, MATERIAL
        # Where: KEY = -1
        #        ELEMENT = element number
        #        TYPE = element type, see section "Element Types"
        #        GROUP = element group number, see command "grps"
        #        MATERIAL= element material number, see command "mats".
        conn = element_connectivity[eid]
        etype = element_type_map.get(element_types[eid], 0)
        numgrp = 0
        nummat = 1

        # rearrange nodal connectivity
        if etype == 4:
            conn[12:16], conn[16:20] = conn[16:20], conn[12:16]
        elif etype == 5:
            conn[9:12], conn[12:15] = conn[12:15], conn[9:12]
        
        frd.write(f" -1{eid:>10d}{etype:>5d}{numgrp:>5d}{nummat:>5d}\n")

        for i in range(0, len(conn), 10):
            # Take up to 10 elements from conn for this line
            line_conn = conn[i:i+10]
            frd.write(" -2" + ''.join(f"{nid:10d}" for nid in line_conn) + '\n')

    frd.write(" -3\n")

    # --- RESULTS ---
    print(f"Writing results", file=sys.__stdout__)
    for step_name, step in odb.steps.items():
        #procType = step.procedureType
        #ictype = ictype_map.get(procType, 4)
        proc = getattr(step, 'procedure', '') or ''
        proc_up = proc.upper() or ''
        # map to your ICTYPE
        if proc_up in ictype_map:
            ictype = ictype_map[proc_up]
        elif 'FREQUENCY' in proc_up:
            ictype = 2
        elif ('DYNAMIC' in proc_up) or ('EXPLICIT' in proc_up) or ('TRANSIENT' in proc_up):
            ictype = 1                                  # time step
        else:
            ictype = 0
        for iframe, frame in enumerate(step.frames):
            if iframe != 0:
                DATA = 0
                # --- DISPLACEMENT (100C) ---
                if 'U' in frame.fieldOutputs:
                    ################### This format is just by guessing based on the previous section and the following content #############
                    # Format:(1X,'   1','P',A6,22X,I2,I12,11X,I1)
                    # Values: KEY, CODE, STRING, DATA, NUMSTP, FORMAT
                    # Where: KEY = 1
                    #        CODE = P
                    #        STRING = Keyword Value
                    #        DATA = result data number
                    #               1 displacement
                    #               2 stress
                    #               3 torsion
                    #               4 force
                    #        NUMSTP = Step number
                    #        FORMAT = Format indicator
                    #                 0 short format
                    #                 1 long format
                    print(f"Writing displacement fields", file=sys.__stdout__)
                    STRING = "STEP"
                    DATA += 1 
                    NUMSTP = iframe
                    FORMAT = 1
                    frd.write(f"    1P{STRING:<6}{DATA:>24d}{NUMSTP:>12d}{FORMAT:>12d}\n") 

                    #>>>frd.write("  100C\n" + "      " + '\n')
                    # --- DISPLACEMENT (100C) HEADER RECORD ---
                    # Format: (1X,' 100','C',6A1,E12.5,I12,20A1,I2,I5,10A1,I2)
                    KEY = ' 100'
                    CODE = 'CL'
                    SETNAME = '  101'  # 5 chars (not used)
                    VALUE = frame.frameValue  # time, freq, etc.
                    NUMNOD = len(nodes)
                    #TEXT = '  DISPLACEMENT'  # 20 chars
                    TEXT = '              '  # 20 chars
                    ICTYPE = ictype  # Analysis type
                    NUMSTP = iframe
                    #ANALYS = proc_up  # ex STATATIC. 10 chars
                    ANALYS = '          '  # ex STATATIC. 10 chars
                    FORMAT_IND = 1  # long format
                    frd.write(f" {KEY}{CODE}"
                            + f"{SETNAME:<5}"
                            + f"{VALUE:12.9f}"
                            + f"{NUMNOD:12d}"
                            + f"{TEXT:<20}"
                            + f"{ICTYPE:2d}"
                            + f"{NUMSTP:5d}"
                            + f"{ANALYS:<10}"
                            + f"{FORMAT_IND:2d}\n")

                    KEY = -4
                    NAME = 'DISP'
                    NCOMP = 4
                    IRTYPE = 1
                    frd.write(" "                     # 1X
                            + f"{KEY:2d}"            # I2
                            + "  "                   # 2X
                            + f"{NAME:<8}"           # 8A1 (left-aligned, space-padded)
                            + f"{NCOMP:5d}"          # I5
                            + f"{IRTYPE:5d}"         # I5
                            + "\n")

                    KEY = -5
                    NAME = 'D1'
                    MENU = 1
                    ICTYPE = 2
                    ICIND1 = 1
                    ICIND2 = 0
                    BLANK1 = '     ' 
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                 # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'D2'
                    MENU = 1
                    ICTYPE = 2
                    ICIND1 = 2
                    ICIND2 = 0
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                 # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'D3'
                    MENU = 1
                    ICTYPE = 2
                    ICIND1 = 3
                    ICIND2 = 0
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                 # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")

                    KEY = -5
                    NAME = 'ALL'
                    MENU = 1
                    ICTYPE = 2
                    ICIND1 = 0
                    ICIND2 = 0
                    IEXIST = 1
                    ICNAME = 'ALL'
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                            + f"{IEXIST:5d}"            # I5
                            + f"{ICNAME:<8}"            # 8A1
                            + "\n")

                    # === write disp on all nodes
                    for v in frame.fieldOutputs['U'].values:
                        u = v.data
                        u = [0 if abs(disp) < 1e-30 else disp for disp in u]
                        frd.write(f" -1{v.nodeLabel:10d}{u[0]:12.5E}{u[1]:12.5E}{u[2]:12.5E}\n")
                    frd.write(" -3\n")

                # --- TEMPERATURE FIELD ---
                if 'NT11' in frame.fieldOutputs:
                    print(f"Writing temperature field", file=sys.__stdout__)
                    STRING = "STEP"
                    DATA += 1 
                    NUMSTP = iframe
                    FORMAT = 1
                    frd.write(f"    1P{STRING:<6}{DATA:>24d}{NUMSTP:>12d}{FORMAT:>12d}\n") 

                    # --- DTEMP HEADER RECORD ---
                    KEY = ' 100'
                    CODE = 'CL'
                    SETNAME = '  101'  # 5 chars (not used)
                    VALUE = frame.frameValue  # time, freq, etc.
                    NUMNOD = len(nodes)
                    #TEXT = '  DISPLACEMENT'  # 20 chars
                    TEXT = '              '  # 20 chars
                    ICTYPE = ictype  # Analysis type
                    NUMSTP = iframe
                    #ANALYS = proc_up  # ex STATATIC. 10 chars
                    ANALYS = '          '  # ex STATATIC. 10 chars
                    FORMAT_IND = 1  # long format
                    frd.write(f" {KEY}{CODE}"
                            + f"{SETNAME:<5}"
                            + f"{VALUE:12.9f}"
                            + f"{NUMNOD:12d}"
                            + f"{TEXT:<20}"
                            + f"{ICTYPE:2d}"
                            + f"{NUMSTP:5d}"
                            + f"{ANALYS:<10}"
                            + f"{FORMAT_IND:2d}\n")

                    KEY = -4
                    NAME = 'NDTEMP'
                    NCOMP = 1
                    IRTYPE = 1
                    frd.write(" "                     # 1X
                            + f"{KEY:2d}"            # I2
                            + "  "                   # 2X
                            + f"{NAME:<8}"           # 8A1 (left-aligned, space-padded)
                            + f"{NCOMP:5d}"          # I5
                            + f"{IRTYPE:5d}"         # I5
                            + "\n")

                    KEY = -5
                    NAME = 'T'
                    MENU = 1
                    ICTYPE = 1
                    ICIND1 = 0
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    tfield = frame.fieldOutputs['NT11']
                    for v in tfield.values:
                        frd.write(f" -1{v.nodeLabel:10d}{v.data:12.5E}\n")
                    frd.write(" -3\n")

                # --- STRESS FIELDS ---
                if 'S' in frame.fieldOutputs:
                    print(f"Writing stress fields", file=sys.__stdout__)
                    STRING = "STEP"
                    DATA += 1 
                    NUMSTP = iframe
                    FORMAT = 1
                    frd.write(f"    1P{STRING:<6}{DATA:>24d}{NUMSTP:>12d}{FORMAT:>12d}\n")
                    KEY = ' 100'
                    CODE = 'CL'
                    SETNAME = '  101'  # 5 chars (not used)
                    VALUE = frame.frameValue  # time, freq, etc.
                    NUMNOD = len(nodes)
                    #TEXT = '  STRESS'  # 20 chars
                    TEXT = '              '  # 20 chars
                    ICTYPE = ictype  # Analysis type
                    NUMSTP = iframe
                    #ANALYS = proc_up  # ex STATATIC. 10 chars
                    ANALYS = '          '  # ex STATATIC. 10 chars
                    FORMAT_IND = 1  # long format
                    frd.write(f" {KEY}{CODE}"
                            + f"{SETNAME:<5}"
                            + f"{VALUE:12.9f}"
                            + f"{NUMNOD:12d}"
                            + f"{TEXT:<20}"
                            + f"{ICTYPE:2d}"
                            + f"{NUMSTP:5d}"
                            + f"{ANALYS:<10}"
                            + f"{FORMAT_IND:2d}\n")

                    KEY = -4
                    NAME = 'STRESS'
                    NCOMP = 6
                    IRTYPE = 1
                    frd.write(" "                     # 1X
                            + f"{KEY:2d}"            # I2
                            + "  "                   # 2X
                            + f"{NAME:<8}"           # 8A1 (left-aligned, space-padded)
                            + f"{NCOMP:5d}"          # I5
                            + f"{IRTYPE:5d}"         # I5
                            + "\n")

                    KEY = -5
                    NAME = 'SXX'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 1
                    ICIND2 = 1
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'SYY'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 2
                    ICIND2 = 2
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'SZZ'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 3
                    ICIND2 = 3
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'SXY'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 1
                    ICIND2 = 2
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'SYZ'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 2
                    ICIND2 = 3
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'SZX'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 3
                    ICIND2 = 1
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")

                    sfield = frame.fieldOutputs['S'].getSubset(position=ELEMENT_NODAL)
                    # Full stress tensor (202C)
                    # frd.write("   -1\n 202C\n")
                    # Sort data by node numbers
                    stress_dict = {}
                    for v in sfield.values:
                        stress_dict[v.nodeLabel] = v.data
                    for s in sorted(stress_dict.keys()):
                        frd.write(f" -1{s:>10d}{stress_dict[s][0]:12.5E}{stress_dict[s][1]:12.5E}{stress_dict[s][2]:12.5E}{stress_dict[s][3]:12.5E}{stress_dict[s][5]:12.5E}{stress_dict[s][4]:12.5E}\n")
                    #>>># Mises (201C)
                    #>>>frd.write("   -1\n 201C\n")
                    #>>>for v in sfield.values:
                    #>>>    s = v.data
                    #>>>    mises = (((s[0]-s[1])**2 + (s[1]-s[2])**2 + (s[2]-s[0])**2 +
                    #>>>             6*(s[3]**2 + s[4]**2 + s[5]**2)) / 2.0) ** 0.5
                    #>>>    frd.write(f"{v.nodeLabel:10d}{mises:20.10e}\n")
                    frd.write(" -3\n")

                # --- STRAIN FIELDS (203C) ---
                if 'E' in frame.fieldOutputs:
                    print(f"Writing strain fields", file=sys.__stdout__)
                    STRING = "STEP"
                    DATA += 1 
                    NUMSTP = iframe
                    FORMAT = 1
                    frd.write(f"    1P{STRING:<6}{DATA:>24d}{NUMSTP:>12d}{FORMAT:>12d}\n") 
                    KEY = ' 100'
                    CODE = 'CL'
                    SETNAME = '  101'  # 5 chars (not used)
                    VALUE = frame.frameValue  # time, freq, etc.
                    NUMNOD = len(nodes)
                    #TEXT = '  STRAIN'  # 20 chars
                    TEXT = '              '  # 20 chars
                    ICTYPE = ictype  # Analysis type
                    NUMSTP = iframe 
                    #ANALYS = proc_up  # ex STATATIC. 10 chars
                    ANALYS = '          '  # ex STATATIC. 10 chars
                    FORMAT_IND = 1  # long format
                    frd.write(f" {KEY}{CODE}"
                            + f"{SETNAME:<5}"
                            + f"{VALUE:12.9f}"
                            + f"{NUMNOD:12d}"
                            + f"{TEXT:<20}"
                            + f"{ICTYPE:2d}"
                            + f"{NUMSTP:5d}"
                            + f"{ANALYS:<10}"
                            + f"{FORMAT_IND:2d}\n")

                    KEY = -4
                    NAME = 'TOSTRAIN'
                    NCOMP = 6
                    IRTYPE = 1
                    frd.write(" "                     # 1X
                            + f"{KEY:2d}"            # I2
                            + "  "                   # 2X
                            + f"{NAME:<8}"           # 8A1 (left-aligned, space-padded)
                            + f"{NCOMP:5d}"          # I5
                            + f"{IRTYPE:5d}"         # I5
                            + "\n")

                    KEY = -5
                    NAME = 'EXX'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 1
                    ICIND2 = 1
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'EYY'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 2
                    ICIND2 = 2
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'EZZ'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 3
                    ICIND2 = 3
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'EXY'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 1
                    ICIND2 = 2
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'EYZ'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 2
                    ICIND2 = 3
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'EZX'
                    MENU = 1
                    ICTYPE = 4
                    ICIND1 = 3
                    ICIND2 = 1
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                    #       + f"{0:5d}"                  # I5 (5th integer field, unused here ¡÷ 0)
                            + "     "                   # 5X
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    efield = frame.fieldOutputs['E'].getSubset(position=ELEMENT_NODAL)
                    # frd.write("   -1\n 203C\n")
                    # Sort data by node numbers
                    strain_dict = {}
                    for v in efield.values:
                        strain_dict[v.nodeLabel] = v.data
                    for s in sorted(strain_dict.keys()):
                        frd.write(f" -1{s:>10d}{strain_dict[s][0]:12.5E}{strain_dict[s][1]:12.5E}{strain_dict[s][2]:12.5E}{strain_dict[s][3]:12.5E}{strain_dict[s][5]:12.5E}{strain_dict[s][4]:12.5E}\n")
                    frd.write(" -3\n")

                # --- FORCE ---
                if 'NFORC1' in frame.fieldOutputs:
                    print(f"Writing force fields", file=sys.__stdout__)
                    STRING = "STEP"
                    DATA += 1 
                    NUMSTP = iframe
                    FORMAT = 1
                    frd.write(f"    1P{STRING:<6}{DATA:>24d}{NUMSTP:>12d}{FORMAT:>12d}\n") 

                    #>>>frd.write("  100C\n" + "      " + '\n')
                    # --- FORC (100C) HEADER RECORD ---
                    # Format: (1X,' 100','C',6A1,E12.5,I12,20A1,I2,I5,10A1,I2)
                    KEY = ' 100'
                    CODE = 'CL'
                    SETNAME = '  101'  # 5 chars (not used)
                    VALUE = frame.frameValue  # time, freq, etc.
                    NUMNOD = len(nodes)
                    #TEXT = '  DISPLACEMENT'  # 20 chars
                    TEXT = '              '  # 20 chars
                    ICTYPE = ictype  # Analysis type
                    NUMSTP = iframe
                    #ANALYS = proc_up  # ex STATATIC. 10 chars
                    ANALYS = '          '  # ex STATATIC. 10 chars
                    FORMAT_IND = 1  # long format
                    frd.write(f" {KEY}{CODE}"
                            + f"{SETNAME:<5}"
                            + f"{VALUE:12.9f}"
                            + f"{NUMNOD:12d}"
                            + f"{TEXT:<20}"
                            + f"{ICTYPE:2d}"
                            + f"{NUMSTP:5d}"
                            + f"{ANALYS:<10}"
                            + f"{FORMAT_IND:2d}\n")

                    KEY = -4
                    NAME = 'FORC'
                    NCOMP = 4
                    IRTYPE = 1
                    frd.write(" "                     # 1X
                            + f"{KEY:2d}"            # I2
                            + "  "                   # 2X
                            + f"{NAME:<8}"           # 8A1 (left-aligned, space-padded)
                            + f"{NCOMP:5d}"          # I5
                            + f"{IRTYPE:5d}"         # I5
                            + "\n")

                    KEY = -5
                    NAME = 'F1'
                    MENU = 1
                    ICTYPE = 2
                    ICIND1 = 1
                    ICIND2 = 0
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                            + f"{'':<5}"                # 5A1
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'F2'
                    MENU = 1
                    ICTYPE = 2
                    ICIND1 = 2
                    ICIND2 = 0
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                            + f"{'':<5}"                # 5A1
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")
                    KEY = -5
                    NAME = 'F3'
                    MENU = 1
                    ICTYPE = 2
                    ICIND1 = 3
                    ICIND2 = 0
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                            + f"{'':<5}"                # 5A1
                            + f"{'':<8}"                # 8A1 (empty, space-padded)
                            + "\n")

                    KEY = -5
                    NAME = 'ALL'
                    MENU = 1
                    ICTYPE = 2
                    ICIND1 = 0
                    ICIND2 = 0
                    IEXIST = 1
                    ICNAME = 'ALL'
                    frd.write(" "                        # 1X
                            + f"{KEY:2d}"               # I2
                            + "  "                      # 2X
                            + f"{NAME:<8}"              # 8A1
                            + f"{MENU:5d}"              # I5
                            + f"{ICTYPE:5d}"            # I5
                            + f"{ICIND1:5d}"            # I5
                            + f"{ICIND2:5d}"            # I5
                            + f"{IEXIST:5d}"            # I5
                            + f"{ICNAME:<8}"            # 8A1
                            + "\n")
                
                    # === write disp on all nodes
                    nf = [{v.nodeLabel: v.data*(-1) for v in frame.fieldOutputs[f'NFORC{i}'].values} for i in range(1, 4)]
                    for n in sorted(nf[0]): 
                        frd.write(f" -1{n:>10d}{nf[0][n]:12.5E}{nf[1][n]:12.5E}{nf[2][n]:12.5E}\n")
                    frd.write(" -3\n")
            
    # --- FINAL END BLOCK ---
    frd.write("9999\n")

odb.close()
print(f"Finished writing: {output_frd_path}", file=sys.__stdout__)
