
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


    async def send_action(self, steering=0.0, throttle=0.0, brake=0.0):
        if self.websocket is None:
            raise RuntimeError("Not connected to Unity")

        action = {
            "type": "action",
            "steering": max(-1.0, min(1.0, steering)),
            "throttle": max(-1.0, min(1.0, throttle)),
            "brake": max(0.0, min(1.0, brake))
        }

        await self.websocket.send(json.dumps(action))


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

        await controller.initialize(car_count=50)

    except Exception as e:
        print("Error:", e)

    finally:
        await controller.close()


if __name__ == "__main__":
    asyncio.run(main())
