
import asyncio
import json
import websockets


SERVER_URI = "ws://127.0.0.1:2027"


class NetworkInput:

    def __init__(self, uri=SERVER_URI):
        self.uri = uri
        self.websocket = None


    async def connect(self):
        self.websocket = await websockets.connect(self.uri)
        print("Connected to Unity!")


    async def send_actions(self, actions):
        if self.websocket is None:
            raise RuntimeError("WebSocket is not connected")

        message = {
            "type": "action",
            "actions": actions
        }

        await self.websocket.send(json.dumps(message))


    async def initialize(self, car_count=1, track_number=0, raycast_count=5):
        if self.websocket is None:
            raise RuntimeError("WebSocket is not connected")

        message = {
            "type": "initialization",
            "car_count": car_count,
            "track_number": track_number,
            "raycast_count": raycast_count
        }

        await self.websocket.send(json.dumps(message))


    async def close(self):
        if self.websocket is not None:
            await self.websocket.close()
            self.websocket = None


async def main():
    controller = NetworkInput()

    try:
        await controller.connect()
        await controller.initialize(car_count=2)

        actions = [
            {"car_id": 0, "steering": 0.5, "throttle": 1.0, "brake": 0.0},
            {"car_id": 1, "steering": -0.2, "throttle": 0.8, "brake": 0.0}
        ]

        for _ in range(150):
            await controller.send_actions(actions)
            await asyncio.sleep(0.0084)   #120Hz (same as unity)

    except Exception as e:
        print("Error:", e)
    finally:
        await controller.close()



if __name__ == "__main__":
    asyncio.run(main())
