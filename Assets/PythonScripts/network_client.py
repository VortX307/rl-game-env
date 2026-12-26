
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

    async def receive_observations(self):
        if self.websocket is None:
            raise RuntimeError("WebSocket is not connected")

        message = await self.websocket.recv()
        return json.loads(message)

    async def step(self, actions):
        await self.send_actions(actions)
        return await self.receive_observations()

    async def initialize(self, car_count=1, track_number=0,
                         raycast_count=8, raycast_length=10.0):

        if self.websocket is None:
            raise RuntimeError("WebSocket is not connected")

        message = {
            "type": "initialization",
            "car_count": car_count,
            "track_number": track_number,
            "raycast_count": raycast_count,
            "raycast_length": raycast_length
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

        await controller.initialize(
            car_count=2,
            track_number=0,
            raycast_count=8,
            raycast_length=10.0
        )

        actions = [
            {"car_id": 0, "steering": 0.5, "throttle": 1.0, "brake": 0.0},
            {"car_id": 1, "steering": -0.2, "throttle": 0.8, "brake": 0.0}
        ]

        for step in range(150):

            observation = await controller.step(actions)

            if step % 10 == 0:
                print(f"\nSimulation step: {observation['step']}")

                for car in observation["cars"]:
                    print(f"\nCar {car['car_id']}")
                    print("On road:", car["is_on_road"])
                    print("Raycasts:", car["raycast_readings"])
                    print("Finished lap:", car["finished_lap"])
                    print("Lap count:", car["lap_count"])
                    print("Speed:", car["speed"], "km/h")
                    print("Spline distance:", car["spline_distance"], "m")
                    print("Track progress:", car["track_progress"] * 100, "%")
                    print("Heading error:", car["heading_error"], "degrees")

    except Exception as e:
        print("Error:", e)

    finally:
        await controller.close()


if __name__ == "__main__":
    asyncio.run(main())
