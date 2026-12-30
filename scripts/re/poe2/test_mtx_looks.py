import os
import sys
import tempfile
import unittest
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mtx_looks  # noqa: E402


class UnconvertedTests(unittest.TestCase):
    """Which cosmetics are still fitted to PoE1's bodies, on made-up model files."""

    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = folder.name
        for name, version in (("old", 2), ("new", 5)):
            self.write(f"{name}.smd", b"\0" * 9 + b"DOLm" + bytes([version]) + b"\0" * 8)
            self.write(f"{name}.sm", f'version 5\nSkinnedMeshData "{name}.smd"\n'.encode("utf-16"))
            self.write(f"{name}.ao", f'SkinMesh\n{{\n\tskin = "{name}.sm"\n}}\n'.encode("utf-16"))
        for target, new in (("cached", lambda p: os.path.join(self.folder, p)), ("fetch", lambda paths: None)):
            patch = mock.patch.object(mtx_looks.dat, target, new)
            patch.start()
            self.addCleanup(patch.stop)

    def write(self, name, data):
        path = os.path.join(self.folder, name)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "wb") as f:
            f.write(data)

    @staticmethod
    def visual(poe2=None, poe1=None):
        return {c: v for a, b in mtx_looks.BODIES for c, v in ((a, poe2), (b, poe1))}

    def test_every_body_in_poe1s_shape_is_unconverted(self):
        self.assertEqual({1}, mtx_looks.unconverted({1: self.visual(poe1=["old.ao"]), 2: self.visual(poe1=["new.ao"])}))

    def test_poe2s_own_model_files_win(self):
        self.assertEqual(set(), mtx_looks.unconverted({1: self.visual(poe2=["new.sm"], poe1=["old.ao"])}))

    def test_one_converted_body_is_enough(self):
        row = self.visual(poe1=["old.ao"])
        row["_50"] = ["new.ao"]
        self.assertEqual(set(), mtx_looks.unconverted({1: row}))

    def test_no_or_missing_files_say_nothing(self):
        self.assertEqual(set(), mtx_looks.unconverted({1: self.visual(), 2: self.visual(poe1=["gone.ao"])}))

    def test_inherited_ao_extends_is_followed(self):
        self.write("recolor.ao", 'extends "old"\n'.encode("utf-16"))
        self.assertEqual({1}, mtx_looks.unconverted({1: self.visual(poe1=["recolor.ao"])}))

    def test_extra_poe2_body_columns_count_as_converted(self):
        row = self.visual(poe1=["old.ao"])
        row["_69"] = ["new.ao"]
        self.assertEqual(set(), mtx_looks.unconverted({1: row}))

    def test_legacy_old_fxgraph_material_is_flagged_unconverted(self):
        self.write("oldshader.mat", '{"graphinstances":[{"parent":"Metadata/Effects/Graphs/General/RotateUVOld.fxgraph"}]}'.encode("utf-8"))
        self.write("legacy.sm", 'version 5\nSkinnedMeshData "new.smd"\nMaterials 1\n\t"oldshader.mat" 1\n'.encode("utf-16"))
        self.write("legacy.ao", 'SkinMesh\n{\n\tskin = "legacy.sm"\n}\n'.encode("utf-16"))
        self.assertEqual({1}, mtx_looks.unconverted({1: self.visual(poe1=["legacy.ao"])}))

    def test_dev_placeholder_names_are_detected(self):
        self.assertTrue(mtx_looks.is_dev_placeholder("[DNT] Minotaur Character Skin"))
        self.assertTrue(mtx_looks.is_dev_placeholder("[DNT-UNUSED] Some Wings"))
        self.assertTrue(mtx_looks.is_dev_placeholder("[DNT]Some Portal"))
        self.assertTrue(mtx_looks.is_dev_placeholder("OLD VERSION - DO NOT USE"))
        self.assertTrue(mtx_looks.is_dev_placeholder("[DO NOT USE] Some Wall"))
        self.assertFalse(mtx_looks.is_dev_placeholder(None))
        self.assertFalse(mtx_looks.is_dev_placeholder("Arbiter of Ash Portal Effect"))
        self.assertIn(29, mtx_looks.ARMOR_GROUPS)

    def test_broken_asset_chains_catches_missing_dds_and_removed_old_fxgraphs_only(self):
        self.write("Art/ok.dds.header", b"\x03\x00\x00\x00")
        self.write("Art/ok.mat", '{"graphinstances":[{"parent":"Metadata/Effects/Graphs/General/Masks/MASK_GroundThreshold.fxgraph","custom_parameters":[{"name":"T","parameters":[{"path":"Art/ok.dds"}]}]}]}'.encode("utf-8"))
        self.write("Metadata/ok.ao", 'SkinMesh\n{\n\tskin = "Art/ok.mat"\n}\n'.encode("utf-16"))
        self.write("Art/missdds.mat", '{"graphinstances":[{"custom_parameters":[{"name":"T","parameters":[{"path":"Art/missing_tex.dds"}]}]}]}'.encode("utf-8"))
        self.write("Metadata/missdds.ao", 'SkinMesh\n{\n\tskin = "Art/missdds.mat"\n}\n'.encode("utf-16"))
        self.write("Art/flip.mat", '{"graphinstances":[{"parent":"Metadata/Effects/Graphs/General/FlipbookOld.fxgraph"}]}'.encode("utf-8"))
        self.write("Metadata/flip.ao", 'SkinMesh\n{\n\tskin = "Art/flip.mat"\n}\n'.encode("utf-16"))
        broken = mtx_looks.broken_asset_chains({1: ["Metadata/ok.ao"], 2: ["Metadata/missdds.ao"], 3: ["Metadata/flip.ao"]})
        self.assertEqual({2, 3}, broken)


if __name__ == "__main__":
    unittest.main()
