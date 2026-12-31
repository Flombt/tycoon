"""Offline contract tests using fabricated purchase records. No publisher credentials or live transactions."""
import io
import json
import os
import sqlite3
import tempfile
import unittest
from concurrent.futures import ThreadPoolExecutor
from contextlib import closing

from service import create, digest


class Receipts(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.db = os.path.join(directory.name,"ledger.sqlite")
        self.details = dict(quantity=1, refundableQuantity=1, consumptionState="CONSUMPTION_STATE_YET_TO_BE_CONSUMED")
        self.receipt = dict(purchaseStateContext=dict(purchaseState="PURCHASED"), obfuscatedExternalAccountId=digest("a"*64),
                            productLineItem=[dict(productId="gems_25", productOfferDetails=self.details)])
        self.app = create("org.example.park", self.db, fetch=lambda p,t: self.receipt)

    def call(self, url="/verify", account="a"*64, sku="gems_25", token="test-order-01", data=None):
        data = data if data is not None else json.dumps(dict(token=token,product=sku)).encode()
        context = dict(HTTP_AUTHORIZATION="Bearer "+account,REQUEST_METHOD="POST",CONTENT_TYPE="application/json",
                       CONTENT_LENGTH=str(len(data)),PATH_INFO=url)
        context["wsgi.input"] = io.BytesIO(data)
        status = []
        body = b"".join(self.app(context,lambda code,headers: status.append(code)))
        return int(status[0].split()[0]), json.loads(body)

    def test_interruption_and_replay(self):
        status, pending = self.call()
        self.assertEqual(status,200)
        self.assertEqual(pending,dict(product="gems_25",grant=digest("test-order-01"),delivered=False))
        self.assertEqual(self.call()[1],pending)
        self.assertEqual(self.call("/complete",account="b"*64)[0],400)
        self.assertEqual(self.call("/complete",sku="gems_300")[0],400)
        for route in ("/complete","/complete","/verify"):
            self.assertEqual(self.call(route),(200,dict(pending,delivered=True)))
        with closing(sqlite3.connect(self.db)) as db:
            self.assertEqual(db.execute("SELECT COUNT(*) FROM grants").fetchone()[0],1)

    def test_only_completed_purchases(self):
        for state in ("PENDING","CANCELLED",None):
            self.receipt["purchaseStateContext"]["purchaseState"]=state
            self.assertEqual(self.call()[0],400)
        self.assertEqual(self.call("/complete")[0],400)

    def test_items(self):
        for field,value in (("quantity",2),("refundableQuantity",0),("consumptionState","CONSUMPTION_STATE_CONSUMED")):
            before=self.details[field]
            self.details[field]=value
            self.assertEqual(self.call()[0],400)
            self.details[field]=before
        self.receipt["productLineItem"] *= 2
        self.assertEqual(self.call()[0],400)

    def test_binding_and_environment(self):
        self.assertEqual(self.call(account="b"*64)[0],400)
        self.assertEqual(self.call(sku="gems_300")[0],400)
        self.assertEqual(self.call(sku="unknown")[0],400)
        self.receipt["testPurchaseContext"]={}
        self.assertEqual(self.call()[0],400)
        self.app=create("org.example.park",self.db,fetch=lambda p,t:self.receipt,sandbox=True)
        self.assertEqual(self.call()[0],200)

    def test_concurrent(self):
        with ThreadPoolExecutor(5) as pool:
            result=list(pool.map(lambda _:self.call(),range(20)))
            self.assertEqual(len({x[1]["grant"] for x in result}),1)
            confirmed=list(pool.map(lambda _:self.call("/complete"),range(10)))
            self.assertTrue(all(x[1]["delivered"] for x in confirmed))
        with closing(sqlite3.connect(self.db)) as db:
            self.assertEqual(db.execute("SELECT COUNT(*) FROM grants WHERE fulfilled IS NOT NULL").fetchone()[0],1)

    def test_no_grant_when_unavailable(self):
        self.app=create("org.example.park",self.db,fetch=lambda p,t:1/0)
        self.assertEqual(self.call(),(503,{}))
        self.assertEqual(self.call("/complete")[0],400)

    def test_malformed(self):
        self.assertEqual(self.call(account="")[0],401)
        self.assertEqual(self.call(data=b"[]")[0],400)
        self.assertEqual(self.call(data=b"x"*8200)[0],413)
        self.assertEqual(self.call(token="")[0],400)


if __name__=="__main__":
    unittest.main()
